using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module03
{
    // Ders 3.2: Tahmin (client prediction) ve düzeltme (server reconciliation).
    //
    // 3.1'de client girdisini gönderip sunucunun cevabını BEKLİYORDU → küp geç kalkıyordu.
    // Şimdi her tick (saniyede 30):
    //   Client: girdiye bir numara ver (seq) → küpü HEMEN kendisi yürüt (tahmin)
    //           girdiyi "bekleyenler" listesine koy → sunucuya gönder
    //   Sunucu: girdiyi işle (aynı hareket kodu) → State = { yer, LastSeq = bu numara }
    //   Client: State gelince: LastSeq'e kadar olan girdileri listeden sil (sunucu onları işledi)
    //           sunucunun yerinden başla, hâlâ bekleyen girdileri TEKRAR oynat → düzeltilmiş tahmin
    //           Tahmin doğruysa sonuç aynı yer → hiçbir şey olmaz.
    //           Tahmin yanlışsa (girdi kayboldu, çamuru bilmiyordu) → küp sunucunun dediği yere ÇEKİLİR.
    //
    // NetworkTransform YOK: yeri kendimiz State ile taşıyoruz (NetworkTransform tahminimizin üstüne yazardı).
    public class PredictedPlayer : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),
            new Color(1f, 0.45f, 0.25f),
            new Color(0.3f, 0.85f, 0.4f),
            new Color(0.75f, 0.4f, 0.95f),
        };

        // Çamur: sahnede kahverengi alan. Burada hız düşer. (x, z düzleminde)
        public static readonly Rect Mud = new Rect(-2.5f, 0f, 5f, 3f);
        const float MudSpeedFactor = 0.35f;
        const float Speed = 5f;
        const float ArenaHalfSize = 9f;
        const float FakeLagSeconds = 0.3f;
        const float OutageSeconds = 2f;

        // Sadece sunucu yazar, herkes okur.
        public readonly NetworkVariable<PlayerState> State = new NetworkVariable<PlayerState>();

        // ---- Sahibi (client) ----
        struct PendingInput { public uint Seq; public Vector2 Input; }
        readonly List<PendingInput> pending = new List<PendingInput>();
        readonly List<(float sendAt, uint seq, Vector2 input)> lagQueue = new List<(float, uint, Vector2)>();
        uint seq;
        Vector3 predictedPos;
        Vector2 lastInput;

        bool predict = true;        // [P]
        bool reconcile = true;      // [K] (KIR: kapat)
        bool clientKnowsMud = true; // [M]
        bool fakeLag;               // [L]
        bool showGhost = true;      // [G]
        float outageUntil;          // [X]

        int sentCount, droppedCount, corrections;
        float lastCorrection;

        GameObject ghost;
        Camera cam;
        GUIStyle labelStyle, rich;

        // ---------- Ortak hareket kodu: sunucu da tahmin de bunu kullanır ----------

        public static Vector3 Simulate(Vector3 pos, Vector2 input, float dt, bool knowsMud)
        {
            float speed = Speed;
            if (knowsMud && Mud.Contains(new Vector2(pos.x, pos.z))) speed *= MudSpeedFactor;
            pos += new Vector3(input.x, 0f, input.y) * (speed * dt);
            pos.x = Mathf.Clamp(pos.x, -ArenaHalfSize, ArenaHalfSize);
            pos.z = Mathf.Clamp(pos.z, -ArenaHalfSize, ArenaHalfSize);
            return pos;
        }

        float TickDt => 1f / NetworkManager.NetworkTickSystem.TickRate;
        bool IsRemoteOwner => IsOwner && !IsServer; // tahmin sadece client'ta anlamlı

        // ---------- Spawn ----------

        public override void OnNetworkSpawn()
        {
            name = $"Player {OwnerClientId}";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];

            if (IsServer)
                State.Value = new PlayerState { Position = new Vector3(-3f + 2f * (OwnerClientId % 4), 0.5f, -3f), LastSeq = 0 };

            transform.position = State.Value.Position;
            predictedPos = State.Value.Position;

            if (IsOwner)
                NetworkManager.NetworkTickSystem.Tick += OnTick;

            if (IsRemoteOwner)
            {
                State.OnValueChanged += OnServerState;
                ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ghost.name = "Ghost (sunucunun yeri)";
                Destroy(ghost.GetComponent<Collider>());
                ghost.transform.localScale = Vector3.one * 0.5f;
                ghost.GetComponent<Renderer>().material.color = new Color(0.15f, 0.15f, 0.15f);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager != null && NetworkManager.NetworkTickSystem != null)
                NetworkManager.NetworkTickSystem.Tick -= OnTick;
            State.OnValueChanged -= OnServerState;
            if (ghost != null) Destroy(ghost);
        }

        // ---------- Sahibi: her tick ----------

        void OnTick()
        {
            if (!IsSpawned || !IsOwner) return;

            Vector2 input = ReadInput();
            // Durunca boş girdiyi tekrar tekrar gönderme (bir kez "durdum" yeter).
            // Ama onaylanmamış bir HAREKET girdisi varsa göndermeye devam et: sunucu cevap verince düzeltme gelsin.
            if (input == Vector2.zero && lastInput == Vector2.zero && !pending.Exists(p => p.Input != Vector2.zero)) return;
            lastInput = input;
            seq++;

            if (IsServer)
            {
                // Host: kendisi sunucu, tahmine gerek yok. Girdiyi doğrudan işler.
                ProcessInput(seq, input);
                return;
            }

            if (predict)
            {
                predictedPos = Simulate(predictedPos, input, TickDt, clientKnowsMud);
                pending.Add(new PendingInput { Seq = seq, Input = input });
            }

            if (Time.time < outageUntil) { droppedCount++; return; } // [X] internet yok: girdi kayboldu
            if (fakeLag) { lagQueue.Add((Time.time + FakeLagSeconds, seq, input)); return; }
            Send(seq, input);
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

        void Send(uint s, Vector2 input)
        {
            sentCount++;
            SubmitInputRpc(s, input);
        }

        // ---------- Sunucu ----------

        [Rpc(SendTo.Server)]
        void SubmitInputRpc(uint s, Vector2 input) => ProcessInput(s, input);

        void ProcessInput(uint s, Vector2 input)
        {
            var st = State.Value;
            if (s <= st.LastSeq) return;                 // eski ya da tekrar gelen girdi
            input = Vector2.ClampMagnitude(input, 1f);    // 3.1: girdiye güvenme
            st.Position = Simulate(st.Position, input, TickDt, knowsMud: true); // sunucu çamuru HEP bilir
            st.LastSeq = s;
            State.Value = st;
        }

        // ---------- Sahibi (client): sunucunun cevabı geldi → düzelt ----------

        void OnServerState(PlayerState previous, PlayerState current)
        {
            // Sunucunun işlediği girdileri listeden at. (Kaybolan girdiler de burada gider:
            // sunucu daha büyük bir numarayı işlediyse, arada kalanlar artık hiç gelmeyecek.)
            pending.RemoveAll(p => p.Seq <= current.LastSeq);

            if (!predict || !reconcile) return; // KIR: düzeltme kapalıysa sunucuyu dinlemiyoruz

            // Sunucunun yerinden başla, yoldaki girdileri tekrar oynat.
            Vector3 corrected = current.Position;
            foreach (var p in pending)
                corrected = Simulate(corrected, p.Input, TickDt, clientKnowsMud);

            float error = Vector3.Distance(corrected, predictedPos);
            if (error > 0.01f)
            {
                corrections++;
                lastCorrection = error;
                if (error > 0.3f)
                    Debug.Log($"[3.2] Düzeltme: tahmin {error:F2} m yanlıştı, küp sunucunun dediği yere çekildi");
            }
            predictedPos = corrected;
        }

        // ---------- Her kare ----------

        void Update()
        {
            if (!IsSpawned) return;

            if (IsRemoteOwner)
            {
                HandleKeys();

                // Yapay gecikme kuyruğu
                while (lagQueue.Count > 0 && Time.time >= lagQueue[0].sendAt)
                {
                    Send(lagQueue[0].seq, lagQueue[0].input);
                    lagQueue.RemoveAt(0);
                }

                if (predict) transform.position = predictedPos;            // tahmin: hemen, beklemeden
                else transform.position = Smooth(transform.position);      // 3.1 gibi: sunucuyu bekle

                ghost.SetActive(showGhost);
                ghost.transform.position = State.Value.Position + Vector3.up * 0.9f;
            }
            else if (IsOwner)
            {
                transform.position = State.Value.Position; // host kendi küpü: sunucunun yeri = kendi yeri
            }
            else
            {
                transform.position = Smooth(transform.position); // başkalarının küpü: sunucunun yerine yumuşakça
            }
        }

        Vector3 Smooth(Vector3 from) => Vector3.Lerp(from, State.Value.Position, 1f - Mathf.Exp(-15f * Time.deltaTime));

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.pKey.wasPressedThisFrame)
            {
                predict = !predict;
                pending.Clear();
                predictedPos = State.Value.Position;
            }
            if (kb.kKey.wasPressedThisFrame) reconcile = !reconcile;
            if (kb.mKey.wasPressedThisFrame) clientKnowsMud = !clientKnowsMud;
            if (kb.lKey.wasPressedThisFrame) fakeLag = !fakeLag;
            if (kb.gKey.wasPressedThisFrame) showGhost = !showGhost;
            if (kb.xKey.wasPressedThisFrame)
            {
                outageUntil = Time.time + OutageSeconds;
                Debug.Log($"[3.2] İnternet {OutageSeconds} sn kesildi: girdiler sunucuya gitmeyecek. Yürümeye devam et!");
            }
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
            GUI.Box(new Rect(screen.x - 70, Screen.height - screen.y - 12, 140, 24), $"Oyuncu {OwnerClientId}{me}", labelStyle);
        }

        void DrawPanel()
        {
            rich ??= new GUIStyle(GUI.skin.label) { richText = true };
            GUILayout.BeginArea(new Rect(Screen.width - 400, 10, 390, 330), GUI.skin.box);
            GUILayout.Label("3.2 – Gecikme ve tahmin");

            if (IsServer)
            {
                GUILayout.Label("Sen HOST'sun: girdin ağa çıkmıyor, tahmine gerek yok.");
                GUILayout.Label("Deneyleri virtual player'daki CLIENT'ta yap.");
                GUILayout.Label("Kahverengi alan çamur: orada herkes yavaşlar.");
                GUILayout.EndArea();
                return;
            }

            string Red(string s) => $"<color=#ff7070>{s}</color>";
            GUILayout.Label($"[P] Tahmin: {(predict ? "AÇIK" : Red("kapalı (3.1 gibi bekle)"))}", rich);
            GUILayout.Label($"[K] Düzeltme: {(reconcile ? "AÇIK" : Red("KAPALI (KIR)"))}", rich);
            GUILayout.Label($"[M] Client çamuru biliyor: {(clientKnowsMud ? "evet" : Red("hayır"))}", rich);
            GUILayout.Label($"[L] Yapay gecikme ({FakeLagSeconds * 1000:F0} ms): {(fakeLag ? "AÇIK" : "kapalı")}");
            float left = outageUntil - Time.time;
            GUILayout.Label($"[X] İnternet kes ({OutageSeconds:F0} sn): {(left > 0 ? Red($"KESİK {left:F1} sn") : "bağlı")}", rich);
            GUILayout.Label($"[G] Hayalet (gri küp = sunucunun yeri): {(showGhost ? "görünür" : "gizli")}");
            GUILayout.Space(4);
            GUILayout.Label($"Gönderilen: {sentCount}   kaybolan: {droppedCount}   yolda (onaysız): {pending.Count}");
            GUILayout.Label($"Düzeltme sayısı: {corrections}   son düzeltme: {lastCorrection:F2} m");
            GUILayout.Label($"Tahmin ↔ sunucu farkı: {Vector3.Distance(predictedPos, State.Value.Position):F2} m");
            GUILayout.EndArea();
        }
    }
}
