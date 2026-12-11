using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module03
{
    // Ders 3.1: Sunucu yetkili hareket.
    //
    // 1.4'te sahibi küpü KENDİSİ yürütüyordu (NetworkTransform: Owner). Client "ben buradayım" diyordu.
    // Şimdi:
    //   Sahibi sadece GİRDİSİNİ (hangi tuşlar basılı) sunucuya gönderir   → SubmitInputRpc(girdi)
    //   Sunucu girdiyi kontrol eder (hile var mı?) ve saklar
    //   Sunucu her kare küpü KENDİSİ yürütür                              → transform.position
    //   NetworkTransform (Server) yeni yeri herkese dağıtır, sahibine de.
    // Client artık "nerede olduğuna" karar vermiyor, sadece "ne yapmak istediğini" söylüyor.
    public class ServerMovePlayer : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),
            new Color(1f, 0.45f, 0.25f),
            new Color(0.3f, 0.85f, 0.4f),
            new Color(0.75f, 0.4f, 0.95f),
        };

        [SerializeField] float speed = 5f;
        [SerializeField] float arenaHalfSize = 9f;
        [SerializeField] float fakeLagSeconds = 0.3f;

        // Sunucu ayarı: girdiyi kontrol et. Host [V] ile kapatır (Kır adımı). Herkes için ortak, sadece sunucuda anlamlı.
        static bool serverValidates = true;

        // ---- Sadece sunucuda ----
        Vector2 serverInput;     // bu oyuncunun son kabul edilen girdisi
        string serverLastNote = "";

        // ---- Sadece sahibinde ----
        Vector2 lastSent;
        int rpcCount;
        bool speedHack;          // [H]
        bool fakeLag;            // [L]
        readonly List<(float sendAt, Vector2 input)> delayed = new List<(float, Vector2)>();

        Camera cam;
        GUIStyle labelStyle;

        public override void OnNetworkSpawn()
        {
            name = $"Player {OwnerClientId}";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];

            // Başlangıç yerini de SUNUCU seçer (yetki sunucuda; client'ın yazdığı yer kabul edilmez).
            if (IsServer)
            {
                serverInput = Vector2.zero;
                transform.position = new Vector3(-3f + 2f * (OwnerClientId % 4), 0.5f, -3f);
            }
            if (IsOwner)
            {
                lastSent = Vector2.zero;
                rpcCount = 0;
                delayed.Clear();
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) OwnerUpdate();
            if (IsServer) ServerUpdate();
        }

        // ---------- Sahibi: girdiyi oku ve gönder ----------

        void OwnerUpdate()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.hKey.wasPressedThisFrame) speedHack = !speedHack;
            if (kb.lKey.wasPressedThisFrame) { fakeLag = !fakeLag; }
            if (IsServer && kb.vKey.wasPressedThisFrame)
            {
                serverValidates = !serverValidates;
                Debug.Log($"[3.1] Sunucu girdi kontrolü: {(serverValidates ? "AÇIK" : "KAPALI (KIR)")}");
            }

            Vector2 input = Vector2.zero;
            if (kb.wKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed) input.x -= 1f;
            input = input.normalized;

            // KIR: hile yapan client girdiyi büyütür. Normal client en fazla 1 gönderir.
            if (speedHack) input *= 5f;

            // Sadece girdi DEĞİŞİNCE gönder (tuşa basınca / bırakınca). Her kare göndermeye gerek yok.
            if (input != lastSent)
            {
                lastSent = input;
                if (fakeLag) delayed.Add((Time.time + fakeLagSeconds, input));
                else Send(input);
            }

            // Yapay gecikme: bekleyen girdilerin zamanı geldiyse gönder.
            while (delayed.Count > 0 && Time.time >= delayed[0].sendAt)
            {
                Send(delayed[0].input);
                delayed.RemoveAt(0);
            }
        }

        void Send(Vector2 input)
        {
            rpcCount++;
            SubmitInputRpc(input);
        }

        // ---------- Sunucu: girdiyi kontrol et, küpü yürüt ----------

        [Rpc(SendTo.Server)]
        void SubmitInputRpc(Vector2 input)
        {
            // Client'a güvenme: girdinin boyu en fazla 1 olabilir (tuşlardan daha büyük girdi gelemez).
            if (serverValidates && input.magnitude > 1.01f)
            {
                serverLastNote = $"oyuncu {OwnerClientId} {input.magnitude:F1} boyunda girdi yolladı → 1'e indirildi";
                Debug.LogWarning($"[3.1] Sunucu: {serverLastNote}");
                input = Vector2.ClampMagnitude(input, 1f);
            }
            else
            {
                serverLastNote = $"oyuncu {OwnerClientId} girdisi kabul: ({input.x:F1}, {input.y:F1})";
            }
            serverInput = input;
        }

        void ServerUpdate()
        {
            if (serverInput == Vector2.zero) return;
            Vector3 pos = transform.position + new Vector3(serverInput.x, 0f, serverInput.y) * (speed * Time.deltaTime);

            // Sahanın kenarı da sunucunun kuralı: dışarı çıkılmaz.
            pos.x = Mathf.Clamp(pos.x, -arenaHalfSize, arenaHalfSize);
            pos.z = Mathf.Clamp(pos.z, -arenaHalfSize, arenaHalfSize);
            transform.position = pos;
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
            GUILayout.BeginArea(new Rect(Screen.width - 380, 10, 370, 290), GUI.skin.box);
            GUILayout.Label("3.1 – Sunucu yetkili hareket");
            GUILayout.Label(IsServer ? "Sen HOST'sun: girdin sunucuya gecikmesiz gider." : "Sen CLIENT'sın: girdin ağdan gider, yer ağdan gelir.");

            GUILayout.Label($"Gönderilen girdi: ({lastSent.x:F1}, {lastSent.y:F1})   ·   RPC sayısı: {rpcCount}");
            if (!IsServer)
            {
                ulong rtt = NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId);
                GUILayout.Label($"RTT (gidiş-dönüş): {rtt} ms");
            }

            GUILayout.Label($"[L] Yapay gecikme ({fakeLagSeconds * 1000:F0} ms): {(fakeLag ? "AÇIK" : "kapalı")}   bekleyen: {delayed.Count}");
            GUILayout.Label($"[H] Hız hilesi (girdi x5): {(speedHack ? "<color=#ff7070>AÇIK</color>" : "kapalı")}", Rich);

            if (IsServer)
            {
                GUILayout.Label($"[V] Sunucu girdi kontrolü: {(serverValidates ? "AÇIK" : "<color=#ff7070>KAPALI (KIR)</color>")}", Rich);
                if (serverLastNote.Length > 0) GUILayout.Label("Sunucu (senin küpün): " + serverLastNote);
            }
            GUILayout.Label("WASD: yürü (girdi sunucuya gider, küpü sunucu yürütür)");
            GUILayout.EndArea();
        }

        GUIStyle rich;
        GUIStyle Rich => rich ??= new GUIStyle(GUI.skin.label) { richText = true };
    }
}
