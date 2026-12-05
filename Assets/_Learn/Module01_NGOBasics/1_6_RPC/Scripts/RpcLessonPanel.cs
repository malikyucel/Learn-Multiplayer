using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module01
{
    // Ders 1.6: Sağ üstte tuşları gösteren panel + KIR ayarı.
    // [V] sunucu kontrolünü açar/kapatır. Bu ayar SADECE SUNUCUDA (host penceresinde)
    // bir şey değiştirir, çünkü RequestColorChangeRpc'nin gövdesi sadece orada çalışır.
    public class RpcLessonPanel : MonoBehaviour
    {
        public static bool ServerValidation = true;

        void Awake() => ServerValidation = true; // her Play'de açık başla

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame)
                ServerValidation = !ServerValidation;
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(Screen.width - 350, 10, 340, 135), GUI.skin.box);
            GUILayout.Label("[C]  Sunucudan rengimi değiştirmesini iste (Rpc → Server)");
            GUILayout.Label("[P]  Küpümü herkeste zıplat (Rpc → Everyone)");
            GUILayout.Label("[X]  HİLE: başkasının küpünün rengini değiştirmeyi dene");
            GUILayout.Label("KIR (sadece host penceresinde etkili):");
            GUILayout.Label($"[V]  Sunucu kontrolü:  {(ServerValidation ? "açık" : "KAPALI → hile çalışır")}");
            GUILayout.EndArea();
        }
    }
}
