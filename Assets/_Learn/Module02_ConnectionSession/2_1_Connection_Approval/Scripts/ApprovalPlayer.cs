using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module02
{
    // Ders 2.1: Basit oyuncu. Sahibine göre renk, [WASD] hareket (1.4).
    // DİKKAT: OnNetworkSpawn'da pozisyon AYARLAMIYORUZ.
    // Doğma noktasını artık sunucu, onay sırasında (response.Position) seçiyor.
    // Burada pozisyon yazsaydık o seçimi ezerdik.
    public class ApprovalPlayer : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),   // 0 (host)
            new Color(1f, 0.45f, 0.25f),   // 1
            new Color(0.3f, 0.85f, 0.4f),  // 2
            new Color(0.9f, 0.8f, 0.2f),   // 3
        };

        [SerializeField] float speed = 5f;

        public override void OnNetworkSpawn()
        {
            name = $"Player (owner {OwnerClientId})";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];
            Debug.Log($"[2.1] {name} doğdu: pozisyon {transform.position}");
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
            if (dir != Vector3.zero)
                transform.position += dir.normalized * (speed * Time.deltaTime);
        }
    }
}
