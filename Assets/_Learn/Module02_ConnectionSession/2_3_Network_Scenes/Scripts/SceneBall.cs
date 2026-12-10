using Unity.Netcode;
using UnityEngine;

namespace Learn.Module02
{
    // Ders 2.3: Sunucunun spawn ettiği top. İki çeşidi var:
    //   Kalıcı (beyaz)         → Spawn(destroyWithScene: false): sahne değişince yeni sahneye taşınır.
    //   Sahneyle giden (kırmızı) → Spawn(destroyWithScene: true):  Single sahne değişiminde despawn olur.
    // Hangisi olduğunu herkes görsün diye bir NetworkVariable'da tutuyoruz.
    public class SceneBall : NetworkBehaviour
    {
        public NetworkVariable<bool> Persistent = new NetworkVariable<bool>();

        Camera cam;
        GUIStyle style;

        public override void OnNetworkSpawn()
        {
            GetComponentInChildren<Renderer>().material.color = Persistent.Value ? Color.white : new Color(0.9f, 0.2f, 0.2f);
            Debug.Log($"[2.3] Top spawn oldu ({Label}), sahne: {gameObject.scene.name}");
        }

        public override void OnNetworkDespawn()
        {
            Debug.Log($"[2.3] Top despawn oldu ({Label})");
        }

        string Label => Persistent.Value ? "kalıcı" : "sahneyle gider";

        void OnGUI()
        {
            if (!IsSpawned) return;
            if (cam == null) cam = Camera.main; // sahne değişince kamera da değişir
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 0.7f);
            if (screen.z < 0) return;

            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            GUI.Box(new Rect(screen.x - 55, Screen.height - screen.y - 11, 110, 22), Label, style);
        }
    }
}
