using Unity.Netcode;
using UnityEngine;

namespace Learn.Module03
{
    // Ders 3.5: Mermi. NetworkTransform YOK.
    // Düz giden bir mermi için her kare yer göndermeye gerek yok: spawn mesajı başlangıç yerini ve yönünü
    // (rotation) zaten taşıyor. Her bilgisayar mermiyi o yönde kendisi ilerletir. Ağdan giden: 1 spawn + 1 despawn.
    //
    // ÖNEMLİ (havuz): Bu nesne havuzdan TEKRAR kullanılabilir. Bir önceki hayatından kalan her şeyi
    // OnNetworkSpawn'da sıfırla. Unutursan → KIR adımı.
    public class Bullet : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),
            new Color(1f, 0.45f, 0.25f),
            new Color(0.3f, 0.85f, 0.4f),
            new Color(0.75f, 0.4f, 0.95f),
        };

        public const float Speed = 14f;
        const float Lifetime = 1.5f;
        const float ArenaHalfSize = 9.2f;

        public static bool ForgetReset; // [J] KIR: tekrar kullanılan mermide sayacı sıfırlamayı unut (sunucu)

        float spawnTime;
        bool usedBefore; // bu nesne daha önce bir kez uçtu mu (havuzdan mı geldi)

        public override void OnNetworkSpawn()
        {
            GetComponent<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];

            // Sıfırla: yeni hayat başlıyor.
            if (!(ForgetReset && usedBefore))
                spawnTime = Time.time;
            // KIR açıksa ve mermi havuzdan geldiyse: spawnTime eski hayatından kaldı → "çoktan öldü" sanılır.
        }

        public override void OnNetworkDespawn() => usedBefore = true;

        void Update()
        {
            if (!IsSpawned) return;

            // Herkes: düz ilerle.
            transform.position += transform.forward * (Speed * Time.deltaTime);

            // Sadece sunucu karar verir: süre doldu mu, sahadan çıktı mı?
            if (!IsServer) return;
            Vector3 p = transform.position;
            bool outside = Mathf.Abs(p.x) > ArenaHalfSize || Mathf.Abs(p.z) > ArenaHalfSize;
            if (Time.time - spawnTime > Lifetime || outside)
                NetworkObject.Despawn(true); // true: "yok et" → handler varsa havuzun Destroy'u çağrılır
        }
    }
}
