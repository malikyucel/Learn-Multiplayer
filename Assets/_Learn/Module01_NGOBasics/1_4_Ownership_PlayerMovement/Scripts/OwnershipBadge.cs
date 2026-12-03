using Unity.Netcode;
using UnityEngine;

namespace Learn.Module01
{
    // Ders 1.4: Her oyuncunun üstünde sahiplik bayraklarını gösterir ve
    // küpü sahibine göre boyar.
    // Renk ağdan gelmiyor: her makine OwnerClientId'den AYNI rengi kendisi hesaplıyor.
    public class OwnershipBadge : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),   // 0 (host)
            new Color(1f, 0.45f, 0.25f),   // 1
            new Color(0.3f, 0.85f, 0.4f),  // 2
            new Color(0.9f, 0.8f, 0.2f),   // 3
        };

        Renderer rend;
        Camera cam;
        GUIStyle style;

        public override void OnNetworkSpawn()
        {
            rend = GetComponentInChildren<Renderer>();
            rend.material.color = Palette[OwnerClientId % (ulong)Palette.Length];
            name = $"Player (owner {OwnerClientId})";

            Debug.Log($"[1.4] {name}: IsOwner={IsOwner} IsLocalPlayer={IsLocalPlayer} " +
                      $"IsServer={IsServer} IsClient={IsClient} IsHost={IsHost}");
        }

        void OnGUI()
        {
            if (!IsSpawned) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.2f);
            if (screen.z < 0) return; // kameranın arkasında

            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };

            string text =
                $"OwnerClientId: {OwnerClientId}\n" +
                $"IsOwner: {IsOwner}\n" +
                $"IsLocalPlayer: {IsLocalPlayer}";

            // OnGUI'de y ekseni yukarıdan aşağı, WorldToScreenPoint'te aşağıdan yukarı.
            var rect = new Rect(screen.x - 75, Screen.height - screen.y - 50, 150, 50);
            GUI.Box(rect, text, style);
        }
    }
}
