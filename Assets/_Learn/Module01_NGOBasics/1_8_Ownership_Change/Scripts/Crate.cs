using Unity.Netcode;
using UnityEngine;

namespace Learn.Module01
{
    // Ders 1.8: Alınıp bırakılabilen kutu.
    //   Boştayken sahibi SUNUCU. Biri alınca sunucu sahipliği ona verir (ChangeOwnership).
    //   Sahibi olan oyuncu kutuyu taşır: NetworkTransform (Authority = Owner) pozisyonu herkese yayar.
    //   Bırakınca sunucu sahipliği geri alır (RemoveOwnership).
    public class Crate : NetworkBehaviour
    {
        const float PickupRange = 2f;

        // Kutu birinin elinde mi? Sadece sunucu yazar (1.5).
        readonly NetworkVariable<bool> held = new NetworkVariable<bool>(false);

        static readonly Color FreeColor = new Color(0.55f, 0.38f, 0.2f); // kahverengi
        static readonly Color[] OwnerPalette =
        {
            new Color(0.25f, 0.55f, 1f),  // 0
            new Color(1f, 0.45f, 0.25f),  // 1
            new Color(0.3f, 0.85f, 0.4f), // 2
            new Color(0.9f, 0.8f, 0.2f),  // 3
        };

        Renderer rend;
        Camera cam;
        GUIStyle style;

        public bool IsHeld => held.Value;

        public override void OnNetworkSpawn()
        {
            rend = GetComponent<Renderer>();
            held.OnValueChanged += OnHeldChanged;
            UpdateColor(); // 1.5: ilk değeri kendin uygula
        }

        public override void OnNetworkDespawn() => held.OnValueChanged -= OnHeldChanged;

        void OnHeldChanged(bool previous, bool current) => UpdateColor();

        void UpdateColor()
        {
            rend.material.color = held.Value
                ? OwnerPalette[OwnerClientId % (ulong)OwnerPalette.Length]
                : FreeColor;
        }

        // ---------------- Sahiplik olayları (NGO çağırır, her makinede) ----------------

        public override void OnGainedOwnership()
        {
            // Sadece YENİ sahibin makinesinde: "bu kutu artık benim"
            Debug.Log($"[1.8] {name}: sahipliği KAZANDIM (yeni sahip {OwnerClientId}).");
        }

        public override void OnLostOwnership()
        {
            // Sadece ESKİ sahibin makinesinde: "bu kutu artık benim değil"
            Debug.Log($"[1.8] {name}: sahipliği KAYBETTİM.");
        }

        protected override void OnOwnershipChanged(ulong previous, ulong current)
        {
            // HERKESTE: sahip değişti.
            Debug.Log($"[1.8] {name}: sahip {previous} → {current}");
            UpdateColor();

            // Sahibi oyundan çıkarsa kutu sunucuya döner (DontDestroyWithOwner açık).
            // O zaman "elde" durumunu da temizle.
            if (IsServer && current == NetworkManager.ServerClientId && held.Value)
                held.Value = false;
        }

        // ---------------- Sunucu tarafı: sadece PickupPlayer'ın RPC'lerinden çağrılır ----------------

        public bool ServerTryPickup(ulong clientId, Vector3 playerPosition)
        {
            if (!IsServer) return false;

            // Kontroller: boşta mı, yeterince yakın mı?
            if (held.Value)
            {
                Debug.LogWarning($"[1.8 Sunucu] {name}: client {clientId} almak istedi ama kutu zaten {OwnerClientId}'in elinde.");
                return false;
            }
            if (Vector3.Distance(playerPosition, transform.position) > PickupRange + 0.5f)
            {
                Debug.LogWarning($"[1.8 Sunucu] {name}: client {clientId} çok uzakta.");
                return false;
            }

            NetworkObject.ChangeOwnership(clientId); // sahibi artık o client
            held.Value = true;
            Debug.Log($"[1.8 Sunucu] {name}: client {clientId} aldı.");
            return true;
        }

        public bool ServerTryDrop(ulong clientId)
        {
            if (!IsServer) return false;
            if (!held.Value || OwnerClientId != clientId) return false; // elinde değilse bırakamaz

            held.Value = false;
            NetworkObject.RemoveOwnership(); // sahibi tekrar sunucu
            // Sunucu artık yetkili: kutuyu yere indir. NetworkTransform bunu herkese yayar.
            transform.position = new Vector3(transform.position.x, 0.35f, transform.position.z); // kutu 0.7 boyunda
            Debug.Log($"[1.8 Sunucu] {name}: client {clientId} bıraktı.");
            return true;
        }

        public static float Range => PickupRange;

        // ---------------- Taşıma ----------------

        void Update()
        {
            if (!IsSpawned || !held.Value || !IsOwner) return;

            // Sahibi benim ve elimde: oyuncumun üstünde dur. NetworkTransform herkese yayar.
            var player = NetworkManager.LocalClient?.PlayerObject;
            if (player != null)
                transform.position = player.transform.position + Vector3.up * 1.1f;
        }

        void OnGUI()
        {
            if (!IsSpawned) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 0.8f);
            if (screen.z < 0) return;

            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            string text = $"Sahibi: {OwnerClientId}{(IsOwner ? " (BEN)" : "")}\n{(held.Value ? "elde" : "boşta")}";
            GUI.Box(new Rect(screen.x - 55, Screen.height - screen.y - 34, 110, 34), text, style);
        }
    }
}
