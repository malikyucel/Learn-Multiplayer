using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module03
{
    // Ders 3.4: Fizik ve ağ. NetworkRigidbody.
    //
    // Fizik her bilgisayarda aynı sonucu VERMEZ (3.3 notları): küçük farklar büyür.
    // Bu yüzden fiziği TEK bir bilgisayar hesaplar (burada sunucu), diğerleri sonucu (yeri) alır.
    //
    //   Oyuncu (bu script): kinematik Rigidbody. Sahibi yürütür (NetworkTransform Owner).
    //                       Kinematik = fizik onu itemez, ama o başkalarını iter (buldozer gibi).
    //   Top (NetBall):      Sunucu fizik hesaplar. Client'ta kinematik, yeri ağdan gelir.
    //   Gri top (LocalBall): Ağsız. Her bilgisayar kendisi hesaplar → KIR.
    //
    // [Space] Tekme: client "tekmeledim" der (RPC), sunucu topa kuvvet uygular.
    // [K] KIR: tekmeyi RPC'siz, kendi bilgisayarında uygula.
    [RequireComponent(typeof(Rigidbody))]
    public class PhysicsPlayer : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),
            new Color(1f, 0.45f, 0.25f),
            new Color(0.3f, 0.85f, 0.4f),
            new Color(0.75f, 0.4f, 0.95f),
        };

        const float Speed = 5f;
        const float ArenaHalfSize = 8.5f;
        const float KickRadius = 2.2f;
        const float KickForce = 9f;

        Rigidbody body;
        Vector3 input;

        bool kickLocally; // [K] KIR
        int kicksSent, kicksApplied;
        string lastKickInfo = "";

        Camera cam;
        GUIStyle labelStyle, rich;

        void Awake() => body = GetComponent<Rigidbody>();

        public override void OnNetworkSpawn()
        {
            name = $"Player {OwnerClientId}";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];

            // Oyuncu HER YERDE kinematik kalsın. (Prefab'da NetworkRigidbody'nin
            // "Auto Update Kinematic State" ayarı kapalı, yoksa sahibinde fizik açılır ve toplar oyuncuyu iterdi.)
            body.isKinematic = true;

            if (IsOwner)
            {
                var p = new Vector3(-3f + 2f * (OwnerClientId % 4), 0.5f, -4f);
                body.position = p;
                transform.position = p;
            }
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector3 dir = Vector3.zero;
            if (kb.wKey.isPressed) dir.z += 1f;
            if (kb.sKey.isPressed) dir.z -= 1f;
            if (kb.dKey.isPressed) dir.x += 1f;
            if (kb.aKey.isPressed) dir.x -= 1f;
            input = dir.normalized;

            if (kb.spaceKey.wasPressedThisFrame) Kick();
            if (kb.kKey.wasPressedThisFrame) kickLocally = !kickLocally;
            if (kb.tKey.wasPressedThisFrame && LocalBall.Instance != null) LocalBall.Instance.ResetHere();
            if (kb.rKey.wasPressedThisFrame) ResetBallsRpc();
        }

        // Fizik adımında yürü: MovePosition ile giden kinematik gövde, çarptığı topları düzgünce iter.
        void FixedUpdate()
        {
            if (!IsSpawned || !IsOwner) return;
            Vector3 p = body.position + input * (Speed * Time.fixedDeltaTime);
            p.x = Mathf.Clamp(p.x, -ArenaHalfSize, ArenaHalfSize);
            p.z = Mathf.Clamp(p.z, -ArenaHalfSize, ArenaHalfSize);
            body.MovePosition(p);
        }

        // ---------- Tekme ----------

        void Kick()
        {
            // Ağsız gri top: kimseye sormadan, sadece BU bilgisayarda tekmelenir.
            if (LocalBall.Instance != null)
                Push(LocalBall.Instance.Body, transform.position);

            if (kickLocally)
            {
                // KIR: ağdaki toplara da kendi bilgisayarımda kuvvet uygula.
                // Client'ta bu toplar kinematik → AddForce hiçbir şey yapmaz. (Host'ta çalışır: host sunucu.)
                int n = 0;
                foreach (var ball in NetBall.All)
                    if (Push(ball.Body, transform.position)) n++;
                lastKickInfo = $"Yerel tekme: {n} topa AddForce dendi (RPC yok)";
                Debug.Log($"[3.4] {lastKickInfo}. Client'ta toplar kinematik: kıpırdamazlar.");
                return;
            }

            kicksSent++;
            KickRpc(transform.position);
        }

        [Rpc(SendTo.Server)]
        void KickRpc(Vector3 kickerPos, RpcParams rpcParams = default)
        {
            // Sunucu: client'ın söylediği yere değil, kendi bildiği yere bak (3.1: client'a güvenme).
            Vector3 from = transform.position;
            if (Vector3.Distance(from, kickerPos) > 2f)
                Debug.LogWarning($"[3.4] Oyuncu {OwnerClientId} tekme yerini {Vector3.Distance(from, kickerPos):F1} m farklı söyledi, sunucunun bildiği yer kullanıldı.");

            int n = 0;
            foreach (var ball in NetBall.All)
                if (Push(ball.Body, from)) n++;
            ReportKickRpc(n);
        }

        [Rpc(SendTo.Owner)]
        void ReportKickRpc(int ballsHit)
        {
            kicksApplied++;
            lastKickInfo = $"Sunucu {ballsHit} topa tekme uyguladı";
        }

        // Yakındaki bir gövdeye dışarı doğru itiş. Kinematik gövdeye AddForce etkisizdir.
        static bool Push(Rigidbody rb, Vector3 from)
        {
            Vector3 d = rb.position - from;
            d.y = 0f;
            if (d.magnitude > KickRadius) return false;
            Vector3 dir = (d.sqrMagnitude < 0.001f ? Vector3.forward : d.normalized) + Vector3.up * 0.35f;
            rb.AddForce(dir * KickForce, ForceMode.Impulse);
            return true;
        }

        [Rpc(SendTo.Server)]
        void ResetBallsRpc()
        {
            foreach (var ball in NetBall.All) ball.ServerReset();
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

            // Gri topun üstüne bu penceredeki yerini yaz: iki pencerede karşılaştır.
            var lb = LocalBall.Instance;
            if (lb == null) return;
            Vector3 s2 = cam.WorldToScreenPoint(lb.transform.position + Vector3.up * 0.8f);
            if (s2.z < 0) return;
            var p = lb.transform.position;
            GUI.Box(new Rect(s2.x - 80, Screen.height - s2.y - 12, 160, 24), $"AĞSIZ ({p.x:F1}, {p.z:F1})", labelStyle);
        }

        void DrawPanel()
        {
            rich ??= new GUIStyle(GUI.skin.label) { richText = true };
            string Red(string s) => $"<color=#ff7070>{s}</color>";
            GUILayout.BeginArea(new Rect(Screen.width - 410, 10, 400, 250), GUI.skin.box);
            GUILayout.Label("3.4 – NetworkRigidbody");
            GUILayout.Label("WASD yürü (topları it) · [Space] tekme · [R] ağdaki topları sıfırla");

            bool sim = NetBall.All.Count > 0 && NetBall.All[0].SimulatesHere;
            GUILayout.Label($"Bu pencerede ağdaki topların fiziği: {(sim ? "BURADA hesaplanıyor (sunucu)" : "kapalı (kinematik), yer ağdan geliyor")}");
            GUILayout.Space(4);
            GUILayout.Label($"[K] Tekme: {(kickLocally ? Red("YEREL, RPC yok (KIR)") : "RPC ile sunucuya")}", rich);
            GUILayout.Label($"Gönderilen tekme: {kicksSent}   sunucu uyguladı: {kicksApplied}");
            if (lastKickInfo != "") GUILayout.Label(lastKickInfo);
            GUILayout.Space(4);
            GUILayout.Label("Gri top AĞSIZ: her pencere kendisi hesaplar. [T] bu penceredeki gri topu sıfırla.");
            GUILayout.EndArea();
        }
    }
}
