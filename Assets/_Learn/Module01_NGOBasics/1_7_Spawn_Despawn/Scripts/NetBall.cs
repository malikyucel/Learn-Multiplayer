using Unity.Netcode;
using UnityEngine;

namespace Learn.Module01
{
    // Ders 1.7: Sunucunun spawn ettiği top. İleri uçar, 3 saniye sonra sunucu onu despawn eder.
    // Pozisyonu NetworkTransform (Authority = Server) taşır: hareketi sadece sunucu yapar.
    public class NetBall : NetworkBehaviour
    {
        const float Speed = 3f;
        const float Lifetime = 3f;

        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),  // owner 0
            new Color(1f, 0.45f, 0.25f),  // owner 1
            new Color(0.3f, 0.85f, 0.4f), // owner 2
            new Color(0.9f, 0.8f, 0.2f),  // owner 3
        };

        float age;

        public override void OnNetworkSpawn()
        {
            name = $"Ball #{NetworkObjectId} (owner {OwnerClientId})";
            GetComponent<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];
            Debug.Log($"[1.7] {name} spawn oldu ({(IsServer ? "sunucu" : "client")}).");
        }

        public override void OnNetworkDespawn()
        {
            // Sunucu Despawn çağırınca bu HER makinede çalışır, ardından kopya yok edilir.
            Debug.Log($"[1.7] {name} despawn oldu ({(IsServer ? "sunucu" : "client")}).");
        }

        void Start()
        {
            // Spawn edilmemiş top = hayalet. Ağdan haberi yok, sadece bu makinede var.
            if (!IsSpawned)
            {
                name = "Ball (HAYALET, spawn edilmedi)";
                GetComponent<Renderer>().material.color = new Color(0.15f, 0.15f, 0.15f);
            }
        }

        void Update()
        {
            // Ağdaki top: hareket ve ömür sunucunun işi. Client'lar pozisyonu NetworkTransform'dan alır.
            if (IsSpawned && !IsServer) return;

            transform.position += Vector3.forward * (Speed * Time.deltaTime);
            age += Time.deltaTime;
            if (age < Lifetime) return;

            if (IsSpawned)
                NetworkObject.Despawn(); // ağdan çıkar + her makinedeki kopyayı yok et (destroy = true)
            else
                Destroy(gameObject);     // hayalet: sadece bu makinedeki kopya
        }
    }
}
