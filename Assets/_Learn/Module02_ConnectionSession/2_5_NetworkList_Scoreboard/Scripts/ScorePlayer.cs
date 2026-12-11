using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module02
{
    // Ders 2.5: Oyuncu. Sadece yürür (WASD). Puanı oyuncu tutmaz, sahnedeki Scoreboard tutar.
    // Pozisyonu NetworkTransform (Owner yetkili) taşır, sunucu parayı alıp almadığına bununla bakar.
    public class ScorePlayer : NetworkBehaviour
    {
        public static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),   // mavi
            new Color(1f, 0.45f, 0.25f),   // turuncu
            new Color(0.3f, 0.85f, 0.4f),  // yeşil
            new Color(0.75f, 0.4f, 0.95f), // mor
        };

        [SerializeField] float speed = 5f;

        Camera cam;
        GUIStyle labelStyle;

        public override void OnNetworkSpawn()
        {
            name = $"Player {OwnerClientId}";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];

            if (IsOwner)
                transform.position = new Vector3(Random.Range(-3f, 3f), 0.5f, -3f);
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
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1f);
            if (screen.z < 0) return;

            labelStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            string me = IsOwner ? " (sen)" : "";
            GUI.Box(new Rect(screen.x - 70, Screen.height - screen.y - 12, 140, 24), $"Oyuncu {OwnerClientId}{me}", labelStyle);
        }
    }
}
