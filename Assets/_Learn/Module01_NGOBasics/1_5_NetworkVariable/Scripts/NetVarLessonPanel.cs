using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module01
{
    // Ders 1.5: Sağ üstte tuşları gösteren panel + KIR ayarı.
    // Düz MonoBehaviour: ağa bağlanmadan ÖNCE de çalışır, böylece [K]'yı
    // client bağlanmadan önce açabilirsin.
    public class NetVarLessonPanel : MonoBehaviour
    {
        // true ise NetVarPlayer spawn anında mevcut rengi uygulamaz.
        public static bool SkipInitialApply;

        void Awake() => SkipInitialApply = false; // her Play'de kapalı başla

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.kKey.wasPressedThisFrame)
                SkipInitialApply = !SkipInitialApply;
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(Screen.width - 340, 10, 330, 130), GUI.skin.box);
            GUILayout.Label("[Space]  score +1  (ve localScore +1)");
            GUILayout.Label("[C]  colorIndex +1  (sadece sunucu yazabilir)");
            GUILayout.Label("KIR (sadece bu pencere, bağlanmadan önce aç):");
            GUILayout.Label($"[K]  Spawn'da ilk rengi uygula:  {(SkipInitialApply ? "KAPALI" : "açık")}");
            GUILayout.EndArea();
        }
    }
}
