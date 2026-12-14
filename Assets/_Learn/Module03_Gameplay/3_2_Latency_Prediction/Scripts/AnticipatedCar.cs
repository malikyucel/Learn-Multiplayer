using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module03
{
    // Ders 3.2b: AnticipatedNetworkTransform (NGO'nun hazır "tahmin" bileşeni) ve interpolation.
    //
    // İki soru, tek sahne:
    //   1) SÜRÜCÜ (sahibi): Arabayı ben sürüyorum ama yer sunucuda hesaplanıyor. Beklemeden nasıl akıcı giderim?
    //      → AnticipateMove: "sunucu birazdan beni buraya koyacak" deyip arabayı HEMEN oraya koy.
    //      → Sunucunun cevabı gelince NGO arabayı sunucunun yerine çeker ve OnReanticipate'i çağırır.
    //        Biz de: sunucunun yeri + sunucunun HENÜZ görmediği son hareketlerim = yeni tahmin.
    //        (3.2'deki "bekleyen girdileri tekrar oynat" fikrinin aynısı, bu sefer zamana göre.)
    //   2) YOLCU (başkasının arabası): Yer bana sadece tick'te geliyor (bu sahnede saniyede 10).
    //      → Gelen yere ışınlarsan araba 10 FPS gibi kesik görünür.
    //      → Smooth(önceki, yeni, 1 tick): iki yer arasını her karede doldur = interpolation.
    //
    // Yer SUNUCUDA hesaplanır (3.1 gibi): sahibi sadece girdisini gönderir.
    [RequireComponent(typeof(AnticipatedNetworkTransform))]
    public class AnticipatedCar : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),
            new Color(1f, 0.45f, 0.25f),
            new Color(0.3f, 0.85f, 0.4f),
            new Color(0.75f, 0.4f, 0.95f),
        };

        const float Speed = 6f;
        const float ArenaHalfSize = 9f;
        const float FakeLagSeconds = 0.3f;
        const float BigErrorSnap = 1.5f; // bundan büyük hatada yumuşatma yok, direkt ışınla

        static readonly List<AnticipatedCar> All = new List<AnticipatedCar>();

        // Bu bilgisayardaki ayarlar (her pencerenin kendi tuşları).
        static bool interpolateOthers = true; // [I]
        static bool showGhost = true;         // [G]
        static bool passengerCam;             // [C]

        AnticipatedNetworkTransform ant;

        // ---- Sunucu ----
        Vector2 serverInput;

        // ---- Sahibi ----
        bool anticipate = true;   // [P]
        bool reanticipate = true; // [K] (KIR: kapat)
        bool fakeLag;             // [L]
        Vector2 lastSentInput;
        readonly List<(float sendAt, Vector2 input)> lagQueue = new List<(float, Vector2)>();
        // Son hareketlerim: (ne zaman, ne kadar yürüdüm). Sunucu bunları henüz görmemiş olabilir.
        readonly List<(float time, Vector3 delta)> history = new List<(float, Vector3)>();
        int reanticipations;
        float lastError, lastLead;

        // ---- Herkes ----
        int serverUpdates;          // sunucudan kaç yer güncellemesi geldi
        float updatesPerSec, rateTimer;
        int rateCount;

        GameObject ghost;
        Camera cam;
        Vector3 camHomePos;
        Quaternion camHomeRot;
        bool camMoved;
        GUIStyle labelStyle, rich;

        float TickDt => 1f / NetworkManager.NetworkTickSystem.TickRate;
        bool IsRemoteOwner => IsOwner && !IsServer;

        void Awake() => ant = GetComponent<AnticipatedNetworkTransform>();

        // ---------- Spawn ----------

        public override void OnNetworkSpawn()
        {
            name = $"Car {OwnerClientId}";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];
            All.Add(this);

            if (IsServer)
                transform.position = new Vector3(-3f + 2f * (OwnerClientId % 4), 0.5f, -3f);

            // Sunucu hepsini kendi hareket ettirir; ghost/yolcu sadece client'ta anlamlı.
            if (!IsServer)
            {
                ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ghost.name = $"Ghost {OwnerClientId} (sunucunun yeri)";
                Destroy(ghost.GetComponent<Collider>());
                ghost.transform.localScale = Vector3.one * 0.4f;
                ghost.GetComponent<Renderer>().material.color = new Color(0.15f, 0.15f, 0.15f);
            }
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            if (ghost != null) Destroy(ghost);
            if (IsOwner) RestoreCamera();
        }

        // ---------- Sunucudan yeni yer geldi (sadece client'ta çağrılır) ----------
        //
        // Bu çağrıdan hemen ÖNCE NGO arabayı sunucunun yerine koydu (AnticipatedState = AuthoritativeState).
        // Burada hiçbir şey yapmazsak o yerde kalır = "Snap" (ışınlanma).
        // PreviousAnticipatedState = bu güncellemeden önce ekranda olan yer.
        public override void OnReanticipate(double lastRoundTripTime)
        {
            serverUpdates++;
            rateCount++;

            var before = ant.PreviousAnticipatedState;
            var server = ant.AuthoritativeState;

            if (IsOwner)
            {
                if (!anticipate || !reanticipate) return; // KIR: tahmin silindi, araba sunucunun (eski) yerine ışınlandı

                // Sunucunun yeri ne kadar eski? Bir tur süresi (+ yapay gecikme + yarım tick, çünkü sunucu tick'te gönderir).
                float lead = (float)lastRoundTripTime + (fakeLag ? FakeLagSeconds : 0f) + TickDt * 0.5f;
                lastLead = lead;

                // Sunucunun yeri + o süre içinde benim yaptığım hareketler = sunucunun BİRAZDAN söyleyeceği yer.
                Vector3 target = server.Position;
                float since = Time.time - lead;
                foreach (var h in history)
                    if (h.time > since) target += h.delta;
                target = ClampToArena(target);

                lastError = Vector3.Distance(before.Position, target);
                if (lastError > 0.01f) reanticipations++;

                // Küçük hata: yumuşakça düzelt. Büyük hata: direkt git.
                Vector3 pos = lastError > BigErrorSnap ? target : Vector3.Lerp(before.Position, target, 0.5f);
                ant.AnticipateMove(pos);
                return;
            }

            // Başkasının arabası: [I] açıksa, önceki yerden yenisine 1 tick boyunca kay.
            if (interpolateOthers && Vector3.Distance(before.Position, server.Position) < BigErrorSnap * 2f)
                ant.Smooth(before, server, TickDt);
            // [I] kapalı: hiçbir şey yapma → araba yeni yere ışınlandı (kesik görüntü)
        }

        // ---------- Her kare ----------

        void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner) HandleKeys();

            if (IsServer)
            {
                // Sunucu: herkesin arabasını son girdisine göre yürüt. (Host'un kendi arabası dahil.)
                Vector2 input = IsOwner ? ReadInput() : serverInput;
                transform.position = ClampToArena(transform.position + new Vector3(input.x, 0f, input.y) * (Speed * Time.deltaTime));
            }
            else if (IsOwner)
            {
                OwnerClientUpdate();
            }

            if (ghost != null)
            {
                ghost.SetActive(showGhost);
                ghost.transform.position = ant.AuthoritativeState.Position + Vector3.up * 0.8f;
            }

            rateTimer += Time.deltaTime;
            if (rateTimer >= 1f) { updatesPerSec = rateCount / rateTimer; rateCount = 0; rateTimer = 0f; }
        }

        void OwnerClientUpdate()
        {
            Vector2 input = ReadInput();

            // 3.1 gibi: girdi değişince gönder.
            if (input != lastSentInput)
            {
                lastSentInput = input;
                if (fakeLag) lagQueue.Add((Time.time + FakeLagSeconds, input));
                else SubmitInputRpc(input);
            }
            while (lagQueue.Count > 0 && Time.time >= lagQueue[0].sendAt)
            {
                SubmitInputRpc(lagQueue[0].input);
                lagQueue.RemoveAt(0);
            }

            if (!anticipate) return; // tahmin yok: araba sadece sunucu yer gönderince kıpırdar

            // Tahmin: sunucuyu bekleme, hareketi HEMEN yap.
            Vector3 now = transform.position;
            Vector3 next = ClampToArena(now + new Vector3(input.x, 0f, input.y) * (Speed * Time.deltaTime));
            if (next != now)
            {
                ant.AnticipateMove(next);
                history.Add((Time.time, next - now));
            }
            history.RemoveAll(h => h.time < Time.time - 2f);
        }

        [Rpc(SendTo.Server)]
        void SubmitInputRpc(Vector2 input) => serverInput = Vector2.ClampMagnitude(input, 1f);

        static Vector3 ClampToArena(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -ArenaHalfSize, ArenaHalfSize);
            p.z = Mathf.Clamp(p.z, -ArenaHalfSize, ArenaHalfSize);
            return p;
        }

        Vector2 ReadInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            Vector2 input = Vector2.zero;
            if (kb.wKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed) input.x -= 1f;
            return input.normalized;
        }

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.iKey.wasPressedThisFrame) interpolateOthers = !interpolateOthers;
            if (kb.gKey.wasPressedThisFrame) showGhost = !showGhost;
            if (kb.cKey.wasPressedThisFrame) { passengerCam = !passengerCam; if (!passengerCam) RestoreCamera(); }
            if (IsServer) return;
            if (kb.pKey.wasPressedThisFrame) { anticipate = !anticipate; history.Clear(); }
            if (kb.kKey.wasPressedThisFrame) reanticipate = !reanticipate;
            if (kb.lKey.wasPressedThisFrame) fakeLag = !fakeLag;
        }

        // ---------- Yolcu kamerası [C]: başkasının arabasının içine otur ----------

        void LateUpdate()
        {
            if (!IsSpawned || !IsOwner || !passengerCam) return;
            AnticipatedCar other = All.Find(c => c != this && c.IsSpawned);
            if (other == null) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            if (!camMoved) { camHomePos = cam.transform.position; camHomeRot = cam.transform.rotation; camMoved = true; }
            // Kamera arabaya yapışık: araba nasıl hareket ederse görüntü de öyle.
            cam.transform.position = other.transform.position + new Vector3(0f, 2.5f, -4f);
            cam.transform.rotation = Quaternion.Euler(25f, 0f, 0f);
        }

        void RestoreCamera()
        {
            if (!camMoved || cam == null) return;
            cam.transform.SetPositionAndRotation(camHomePos, camHomeRot);
            camMoved = false;
        }

        // ---------- Ekran ----------

        void OnGUI()
        {
            if (!IsSpawned) return;
            DrawLabel();
            if (IsOwner) DrawPanel();
        }

        void DrawLabel()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1f);
            if (screen.z < 0) return;
            labelStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            string me = IsOwner ? " (sen)" : "";
            string rate = IsServer ? "" : $"  {updatesPerSec:F0}/sn";
            GUI.Box(new Rect(screen.x - 80, Screen.height - screen.y - 12, 160, 24), $"Araba {OwnerClientId}{me}{rate}", labelStyle);
        }

        void DrawPanel()
        {
            rich ??= new GUIStyle(GUI.skin.label) { richText = true };
            string Red(string s) => $"<color=#ff7070>{s}</color>";
            GUILayout.BeginArea(new Rect(Screen.width - 420, 10, 410, 330), GUI.skin.box);
            GUILayout.Label($"3.2b – AnticipatedNetworkTransform   (tick: {NetworkManager.NetworkTickSystem.TickRate}/sn)");

            if (IsServer)
            {
                GUILayout.Label("Sen HOST'sun: arabaları sen yürütüyorsun, hepsi sende akıcı.");
                GUILayout.Label("WASD ile sür. CLIENT penceresinde [C] ile arabana binsin,");
                GUILayout.Label("[I] ile interpolation'ı açıp kapatsın.");
                GUILayout.Label($"[C] Yolcu kamerası: {(passengerCam ? "AÇIK" : "kapalı")}");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("<b>Sürücü (senin araban)</b>", rich);
            GUILayout.Label($"[P] Tahmin (AnticipateMove): {(anticipate ? "AÇIK" : Red("kapalı (sunucuyu bekle)"))}", rich);
            GUILayout.Label($"[K] Yeniden tahmin (OnReanticipate): {(reanticipate ? "AÇIK" : Red("KAPALI (KIR)"))}", rich);
            GUILayout.Label($"[L] Yapay gecikme ({FakeLagSeconds * 1000:F0} ms): {(fakeLag ? "AÇIK" : "kapalı")}");
            GUILayout.Label($"Düzeltme: {reanticipations}   son hata: {lastError:F2} m   ileri bakış: {lastLead * 1000:F0} ms");
            GUILayout.Space(4);
            GUILayout.Label("<b>Yolcu (başkalarının arabası)</b>", rich);
            GUILayout.Label($"[I] Interpolation (Smooth): {(interpolateOthers ? "AÇIK" : Red("kapalı (ışınlan)"))}", rich);
            GUILayout.Label($"[C] Yolcu kamerası (başkasının arabasına bin): {(passengerCam ? "AÇIK" : "kapalı")}");
            GUILayout.Label($"[G] Hayalet (gri küp = sunucunun son yeri): {(showGhost ? "görünür" : "gizli")}");
            GUILayout.Space(4);
            GUILayout.Label($"Ekranın: {1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f):F0} FPS   ama yer bilgisi saniyede sadece ~{NetworkManager.NetworkTickSystem.TickRate} kez gelir");
            GUILayout.EndArea();
        }
    }
}
