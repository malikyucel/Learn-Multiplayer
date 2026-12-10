using Unity.Netcode;
using UnityEngine;

namespace Learn.Module02
{
    // Ders 2.3: Sahneye önceden konmuş (in-scene placed) bir NetworkObject'in etiketi.
    // Sahnesi yüklenince kendiliğinden spawn olur, sahnesi kalkınca despawn olur.
    // Console'da bunu görmek için loglar.
    public class SceneTag : NetworkBehaviour
    {
        [SerializeField] string label = "Sahne objesi";

        Camera cam;
        GUIStyle style;

        public override void OnNetworkSpawn()
        {
            Debug.Log($"[2.3] '{label}' spawn oldu (sahne: {gameObject.scene.name}, IsServer={IsServer})");
        }

        public override void OnNetworkDespawn()
        {
            Debug.Log($"[2.3] '{label}' despawn oldu (sahne: {gameObject.scene.name})");
        }

        void OnGUI()
        {
            if (!IsSpawned) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.4f);
            if (screen.z < 0) return;

            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            GUI.Box(new Rect(screen.x - 70, Screen.height - screen.y - 12, 140, 24), label, style);
        }
    }
}
