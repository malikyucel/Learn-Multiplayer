using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Learn.Module02
{
    // Ders 2.3: Ağ üzerinden sahne yönetimi (NetworkSceneManager).
    //
    // Bu script NetworkManager objesinde duruyor. NetworkManager kendini DontDestroyOnLoad yapar,
    // yani sahne değişince bu obje (ve üstündeki ConnectionPanel + SceneLab) yok olmaz.
    //
    // SUNUCU (host penceresi):
    //   - Arena A / Arena B: LoadScene(..., Single) → eski sahne gider, yenisi gelir. Client'lar takip eder.
    //   - Bonus ekle / çıkar: LoadScene(..., Additive) ve UnloadScene → mevcut sahnenin YANINA eklenir.
    //   - İki çeşit top: sahne değişince kalan (destroyWithScene: false) ve giden (true).
    // HERKES: OnSceneEvent ile sahne olaylarını panele yazar.
    // CLIENT: [L] KIR: client olarak sahne yüklemeyi dene.
    public class SceneLab : MonoBehaviour
    {
        // Build Settings'teki sahne adları
        const string ArenaA = "2_3_ArenaA";
        const string ArenaB = "2_3_ArenaB";
        const string Bonus = "2_3_Bonus";

        [SerializeField] SceneBall ballPrefab;

        NetworkManager nm;
        NetworkSceneManager subscribedTo; // hangi NetworkSceneManager'a abone olduk
        string lastStatus = "";
        readonly List<string> log = new List<string>();

        void Start()
        {
            nm = NetworkManager.Singleton;
            // NetworkSceneManager (nm.SceneManager) sadece ağ başlayınca oluşur.
            // O yüzden olaylara başlama anında abone oluyoruz.
            nm.OnServerStarted += SubscribeSceneEvents;
            nm.OnClientStarted += SubscribeSceneEvents;
        }

        void OnDestroy()
        {
            if (nm == null) return;
            nm.OnServerStarted -= SubscribeSceneEvents;
            nm.OnClientStarted -= SubscribeSceneEvents;
            if (subscribedTo != null) subscribedTo.OnSceneEvent -= OnSceneEvent;
        }

        void SubscribeSceneEvents()
        {
            // Host'ta hem OnServerStarted hem OnClientStarted gelir: iki kez abone olma.
            // Her yeni oturumda NGO yeni bir SceneManager yaratır: ona abone ol.
            if (nm.SceneManager == null || nm.SceneManager == subscribedTo) return;
            nm.SceneManager.OnSceneEvent += OnSceneEvent;
            subscribedTo = nm.SceneManager;
        }

        // ======================= HERKES: sahne olayları =======================
        // Sunucuda: kendi olayları + her client'ın "yükledim" haberleri.
        // Client'ta: sadece kendi olayları.
        void OnSceneEvent(SceneEvent e)
        {
            string who = e.ClientId == NetworkManager.ServerClientId ? "sunucu" : $"client {e.ClientId}";
            switch (e.SceneEventType)
            {
                case SceneEventType.Load:
                    Record($"{who}: {e.SceneName} YÜKLENİYOR ({e.LoadSceneMode})");
                    break;
                case SceneEventType.LoadComplete:
                    Record($"{who}: {e.SceneName} yükledi");
                    break;
                case SceneEventType.LoadEventCompleted:
                    // Sadece bir kez gelir: herkes yüklediğinde (ya da süre dolduğunda).
                    Record($"HERKES {e.SceneName} yükledi. Bitiren: [{string.Join(",", e.ClientsThatCompleted)}]" +
                           $" Zaman aşımı: [{string.Join(",", e.ClientsThatTimedOut)}]");
                    break;
                case SceneEventType.Unload:
                    Record($"{who}: {e.SceneName} KALDIRILIYOR");
                    break;
                case SceneEventType.UnloadEventCompleted:
                    Record($"HERKES {e.SceneName} kaldırdı");
                    break;
                case SceneEventType.Synchronize:
                    // Oyuna sonradan katılan client: sunucunun o an açık sahnelerini yükler.
                    Record($"{who}: SENKRONİZASYON başladı (sonradan katıldı)");
                    break;
                case SceneEventType.SynchronizeComplete:
                    Record($"{who}: senkronizasyon bitti");
                    break;
            }
        }

        // ======================= SUNUCU: butonlar =======================

        void LoadSingle(string sceneName)
        {
            // Sadece sunucu çağırabilir. Client'lar otomatik olarak aynı sahneyi yükler.
            var status = nm.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            lastStatus = $"LoadScene({sceneName}, Single) → {status}";
        }

        void LoadBonus()
        {
            var status = nm.SceneManager.LoadScene(Bonus, LoadSceneMode.Additive);
            lastStatus = $"LoadScene({Bonus}, Additive) → {status}";
        }

        void UnloadBonus()
        {
            // UnloadScene, sahnenin adını değil yüklü Scene'in kendisini ister.
            Scene scene = SceneManager.GetSceneByName(Bonus);
            if (!scene.isLoaded) { lastStatus = "Bonus zaten yüklü değil."; return; }
            var status = nm.SceneManager.UnloadScene(scene);
            lastStatus = $"UnloadScene({Bonus}) → {status}";
        }

        void SpawnBall(bool persistent)
        {
            var pos = new Vector3(Random.Range(-4f, 4f), 0.4f, Random.Range(-1f, 3f));
            SceneBall ball = Instantiate(ballPrefab, pos, Quaternion.identity);
            ball.Persistent.Value = persistent; // spawn'dan ÖNCE sunucuda yazmak serbest (1.5)
            // destroyWithScene: true  → Single sahne değişiminde despawn olur
            //                   false → yeni sahneye taşınır (oyuncular da böyle)
            ball.NetworkObject.Spawn(destroyWithScene: !persistent);
            lastStatus = persistent ? "Kalıcı top spawn oldu." : "Sahneyle giden top spawn oldu.";
        }

        // ======================= CLIENT: Kır =======================

        void Update()
        {
            if (nm == null || nm.IsServer || !nm.IsConnectedClient) return;
            var kb = Keyboard.current;
            if (kb != null && kb.lKey.wasPressedThisFrame)
            {
                // KIR: Client sahne yüklemeye çalışıyor. NGO reddeder, hiçbir şey değişmez.
                var status = nm.SceneManager.LoadScene(ArenaB, LoadSceneMode.Single);
                lastStatus = $"KIR: client LoadScene({ArenaB}) → {status}";
                Record(lastStatus);
            }
        }

        // ======================= Panel =======================

        void OnGUI()
        {
            if (nm == null) return;

            GUILayout.BeginArea(new Rect(Screen.width - 430, 10, 420, 470), GUI.skin.box);
            GUILayout.Label("2.3 – Ağ Üzerinden Sahne Yönetimi");

            // Butonlar EN ÜSTTE, sabit yerde. Uzayan yazılar butonların üstünde olsaydı
            // butonları aşağı iter, aynı yere tıklayınca başka bir butona basılırdı.
            if (nm.IsServer)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Arena A (Single)")) LoadSingle(ArenaA);
                if (GUILayout.Button("Arena B (Single)")) LoadSingle(ArenaB);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Bonus ekle (Additive)")) LoadBonus();
                if (GUILayout.Button("Bonus çıkar (Unload)")) UnloadBonus();
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Kalıcı top")) SpawnBall(true);
                if (GUILayout.Button("Sahneyle giden top")) SpawnBall(false);
                GUILayout.EndHorizontal();
            }
            else if (nm.IsConnectedClient)
            {
                GUILayout.Label("Sahneleri sadece sunucu değiştirir. Sen takip edersin.");
                GUILayout.Label("[L] KIR: client olarak Arena B'yi yüklemeyi dene");
            }

            // Bu pencerede şu an yüklü olan sahneler (DontDestroyOnLoad hariç)
            var loaded = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                loaded.Add(SceneManager.GetSceneAt(i).name);
            GUILayout.Label($"Aktif sahne: {SceneManager.GetActiveScene().name}");
            GUILayout.Label($"Yüklü sahneler ({loaded.Count}): {string.Join(", ", loaded)}");

            if (lastStatus.Length > 0) GUILayout.Label("Son: " + lastStatus);

            GUILayout.Label("Sahne olayları:");
            foreach (var line in log) GUILayout.Label("• " + line);
            GUILayout.EndArea();
        }

        void Record(string line)
        {
            Debug.Log($"[2.3] {line}");
            log.Add(line);
            if (log.Count > 8) log.RemoveAt(0);
        }
    }
}
