using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module02
{
    // Ders 2.3: Basit oyuncu. [WASD] hareket, sahibine göre renk, başının üstünde id.
    // Oyuncu objeleri varsayılan olarak destroyWithScene = false ile spawn olur:
    // sahne değişince yok olmaz, yeni sahneye taşınır.
    public class ScenePlayer : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),   // 0 (host)
            new Color(1f, 0.45f, 0.25f),   // 1
            new Color(0.3f, 0.85f, 0.4f),  // 2
            new Color(0.9f, 0.8f, 0.2f),   // 3
            new Color(0.75f, 0.4f, 0.95f), // 4
        };

        [SerializeField] float speed = 5f;
        Camera cam;
        GUIStyle style;

        public override void OnNetworkSpawn()
        {
            name = $"Player (owner {OwnerClientId})";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];

            // Herkes üst üste doğmasın: sahibi kendine rastgele bir yer seçer (id'ye bağlamadan, 2.1 notları).
            if (IsOwner)
                transform.position = new Vector3(Random.Range(-3f, 3f), 0.5f, -2f);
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

        void OnGUI()
        {
            if (!IsSpawned) return;
            if (cam == null) cam = Camera.main; // sahne değişince kamera da değişir
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1f);
            if (screen.z < 0) return;

            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            GUI.Box(new Rect(screen.x - 40, Screen.height - screen.y - 12, 80, 24), $"id {OwnerClientId}", style);
        }
    }
}
