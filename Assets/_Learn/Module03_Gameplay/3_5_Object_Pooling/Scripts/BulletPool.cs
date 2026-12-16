using System.Collections.Generic;
using System.Diagnostics;
using Unity.Netcode;
using UnityEngine;

namespace Learn.Module03
{
    // Ders 3.5: Object pooling. Mermi havuzu.
    //
    // Normalde: Spawn → Instantiate (yeni nesne yarat), Despawn → Destroy (yok et).
    // Saniyede onlarca mermi atınca bu çok sık yaratıp yok etmek demek: yavaş, çöp (GC) üretir, takılma yapar.
    //
    // Havuz: mermileri yok etme, KAPAT ve sakla. Yeni mermi lazım olunca saklanandan birini AÇ ve kullan.
    //
    // NGO'ya "bu prefab'ı sen yaratma, bana sor" demenin yolu: INetworkPrefabInstanceHandler.
    //   NetworkManager.PrefabHandler.AddHandler(bulletPrefab, this)
    //   → Sunucuda InstantiateAndSpawn ve client'ta gelen spawn mesajı Instantiate()'imizi çağırır.
    //   → Despawn olunca (sunucuda da client'ta da) Destroy()'umuzu çağırır.
    // Havuz HER BİLGİSAYARDA ayrı: herkes kendi mermilerini saklar. Ağdan giden yine sadece spawn/despawn mesajı.
    public class BulletPool : MonoBehaviour, INetworkPrefabInstanceHandler
    {
        public static BulletPool Instance { get; private set; }

        [SerializeField] GameObject bulletPrefab;
        [SerializeField] int prewarm = 20;

        public static bool PoolingEnabled = true; // [K] KIR: havuzu kapat (bu pencerede)

        readonly Stack<NetworkObject> pool = new Stack<NetworkObject>();

        // Sayaçlar (bu bilgisayar)
        public int Created { get; private set; }     // Object.Instantiate kaç kez çağrıldı (ön hazırlık hariç)
        public int Destroyed { get; private set; }   // Object.Destroy kaç kez çağrıldı
        public int Reused { get; private set; }      // havuzdan tekrar kullanılan
        public int Active { get; private set; }      // şu an sahnede uçan
        public int InPool => pool.Count;
        public double InstantiateMs { get; private set; } // Instantiate'lere harcanan toplam süre
        public double ReuseMs { get; private set; }       // havuzdan almaya harcanan toplam süre

        public GameObject Prefab => bulletPrefab;

        void Awake() => Instance = this;

        void Start()
        {
            // Başta birkaç mermi hazırla (oyun sırasında Instantiate yapmamak için).
            for (int i = 0; i < prewarm; i++)
            {
                var no = Object.Instantiate(bulletPrefab).GetComponent<NetworkObject>();
                no.gameObject.SetActive(false);
                pool.Push(no);
            }

            // NGO'ya bu prefab'ı bizim yaratıp yok edeceğimizi söyle. Host/Client başlamadan önce olmalı.
            NetworkManager.Singleton.PrefabHandler.AddHandler(bulletPrefab, this);
        }

        void OnDestroy()
        {
            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.PrefabHandler.RemoveHandler(bulletPrefab);
            if (Instance == this) Instance = null;
        }

        // NGO: "bu prefab'tan bir tane lazım"
        public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
        {
            var sw = Stopwatch.StartNew();
            NetworkObject no;
            bool reused = PoolingEnabled && pool.Count > 0;
            if (reused)
            {
                no = pool.Pop();
                no.transform.SetPositionAndRotation(position, rotation);
                no.gameObject.SetActive(true);
                Reused++;
            }
            else
            {
                no = Object.Instantiate(bulletPrefab, position, rotation).GetComponent<NetworkObject>();
                Created++;
            }
            sw.Stop();
            if (reused) ReuseMs += sw.Elapsed.TotalMilliseconds;
            else InstantiateMs += sw.Elapsed.TotalMilliseconds;
            Active++;
            return no;
        }

        // NGO: "bu nesneyle işim bitti"
        public void Destroy(NetworkObject networkObject)
        {
            Active--;
            if (networkObject == null) return;
            if (PoolingEnabled)
            {
                networkObject.gameObject.SetActive(false); // yok etme, kapat
                pool.Push(networkObject);                  // ve sakla
            }
            else
            {
                Object.Destroy(networkObject.gameObject);
                Destroyed++;
            }
        }

        public void ResetStats()
        {
            Created = Destroyed = Reused = 0;
            InstantiateMs = ReuseMs = 0;
        }
    }
}
