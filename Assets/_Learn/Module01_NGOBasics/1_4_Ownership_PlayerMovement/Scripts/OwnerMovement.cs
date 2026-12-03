using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module01
{
    // Ders 1.4: Sadece SAHİBİ olduğun oyuncuyu hareket ettir.
    // Pozisyonu ağa NetworkTransform taşır (Authority Mode = Owner).
    // Bu script ağa hiçbir şey göndermez: sadece kendi kopyasının transform'unu değiştirir.
    //
    // KIR adımları Play içinde tuşla açılıp kapanır (sadece o pencerede geçerli):
    //   [I] IsOwner kontrolünü kapat → tuşlar bu makinedeki BÜTÜN küplere gider
    //   [N] Sahibi olmadığın küplerde NetworkTransform'u kapat → ağdan gelen pozisyon artık uygulanmaz
    public class OwnerMovement : NetworkBehaviour
    {
        [SerializeField] float speed = 5f;

        // static: bu makinedeki bütün küpler aynı ayarı paylaşır.
        static bool ignoreOwnership;
        static bool disableSyncOnOthers;

        NetworkTransform netTransform;

        public override void OnNetworkSpawn()
        {
            netTransform = GetComponent<NetworkTransform>();

            // Başlangıç pozisyonunu da sadece sahip belirler, diğerleri NetworkTransform'dan alır.
            // Oyuncular üst üste doğmasın diye id'ye göre yana kaydır.
            if (IsOwner)
                transform.position = new Vector3(OwnerClientId * 2f - 1f, 0.5f, 0f);
        }

        public override void OnNetworkDespawn()
        {
            // Oturum kapanınca kır ayarlarını sıfırla.
            if (IsOwner) { ignoreOwnership = false; disableSyncOnOthers = false; }
        }

        void Update()
        {
            // Spawn olmadan önce IsOwner anlamsız (bkz. ders 1.3).
            if (!IsSpawned) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            // Tuşları sadece kendi küpümüz dinlesin, yoksa her küp ayarı bir kez daha çevirirdi.
            if (IsOwner)
            {
                if (kb.iKey.wasPressedThisFrame) ignoreOwnership = !ignoreOwnership;
                if (kb.nKey.wasPressedThisFrame) disableSyncOnOthers = !disableSyncOnOthers;
            }

            // Sahibi olmadığım küpte NetworkTransform açık mı? (Kır adımı 2)
            // Kapalıyken ağdan gelen pozisyon bu kopyaya uygulanmaz.
            if (!IsOwner && netTransform != null)
                netTransform.enabled = !disableSyncOnOthers;

            // ALTIN KURAL: input'u sadece sahip okur.
            // Bu satır olmasa her makinedeki her kopya klavyeyi dinlerdi.
            if (!IsOwner && !ignoreOwnership) return;

            Vector3 dir = Vector3.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    dir.z += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  dir.z -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  dir.x -= 1f;

            if (dir != Vector3.zero)
                transform.position += dir.normalized * (speed * Time.deltaTime);
            // Not: Sahibi olmadığımız küpü burada oynatsak bile, NetworkTransform açıksa
            // bu kareden sonra (çizimden önce) pozisyonu sahibinden gelen değerle ezer.
        }

        void OnGUI()
        {
            // Paneli sadece kendi küpümüz çizsin (her pencerede bir tane).
            if (!IsSpawned || !IsOwner) return;

            GUILayout.BeginArea(new Rect(Screen.width - 330, 10, 320, 120), GUI.skin.box);
            GUILayout.Label("KIR modu (sadece bu pencere)");
            GUILayout.Label($"[I] IsOwner kontrolü:  {(ignoreOwnership ? "KAPALI → tuşlar bütün küplere gider" : "açık")}");
            GUILayout.Label($"[N] Diğer küplerde NetworkTransform:  {(disableSyncOnOthers ? "KAPALI → ağdan pozisyon gelmez" : "açık")}");
            GUILayout.EndArea();
        }
    }
}
