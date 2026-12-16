using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Learn.Module04
{
    // Ders 4.3: Dedicated server. Sunucu kimsenin oyununda değil, AYRI bir programda çalışır.
    //
    // Şimdiye kadar hep "Host" vardı: bir oyuncu hem oynuyor hem sunucuyu çalıştırıyordu.
    // Host oyundan çıkınca oyun bitiyordu (4.2 Deney 3). Dedicated server'da:
    //   - Sunucu ekranı olmayan, oyuncusu olmayan bir programdır. Sadece oyunu hesaplar.
    //   - Kendi kendine başlar: buton yok, StartServer'ı bu script çağırır.
    //   - Oyuncuların hepsi client'tır. Kimse "host avantajı" (0 ms ping) almaz.
    //   - Bir oyuncu çıkınca oyun bitmez. Sunucu kapatılana kadar yaşar.
    //
    // Bu script her build'de var ama SADECE sunucu olarak başlatılan programda çalışır.
    // Sunucu mu? → Dedicated Server build'i (UNITY_SERVER), ya da -batchmode, ya da -server argümanı.
    public class ServerBootstrap : MonoBehaviour
    {
        [Tooltip("Sunucu saniyede en fazla kaç kare dönsün. Ekran yok, daha fazlası boşa CPU yakmaktır.")]
        public int serverFps = 30;

        NetworkManager nm;
        bool isServerProcess;
        int frames;
        float nextReport;
        float startTime;

        void Start()
        {
            isServerProcess = IsServerProcess();
            if (!isServerProcess) return; // normal oyunda (editör, client build) hiçbir şey yapma

            nm = NetworkManager.Singleton;
            var transport = (UnityTransport)nm.NetworkConfig.NetworkTransport;

            // Komut satırından ayar: -port 7777  (aynı bilgisayarda birden fazla sunucu açmak için farklı port)
            ushort port = ushort.TryParse(GetArg("-port"), out var p) ? p : (ushort)7777;
            // Dinleme adresi 0.0.0.0 = bu bilgisayarın bütün ağ kartlarından gelen bağlantıyı kabul et
            // (127.0.0.1 deseydik sadece aynı bilgisayardan bağlanılabilirdi).
            transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");

            if (HasArg("-nocap"))
            {
                // KIR: kare sınırı yok. Ekransız program "olabildiğince hızlı" döner, bir CPU çekirdeğini tamamen yer.
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Log("KIR: -nocap. Kare sınırı KAPALI. Görev Yöneticisi'nde CPU kullanımına bak.");
            }
            else
            {
                QualitySettings.vSyncCount = 0; // ekran yok, vSync anlamsız
                Application.targetFrameRate = serverFps;
            }

            nm.OnClientConnectedCallback += id => Log($"Oyuncu bağlandı: id={id}  toplam={nm.ConnectedClientsIds.Count}");
            nm.OnClientDisconnectCallback += id => Log($"Oyuncu ayrıldı: id={id}  toplam={nm.ConnectedClientsIds.Count}");

            Log($"Sunucu başlatılıyor. Port={port}  batchmode={Application.isBatchMode}  " +
                $"grafik={SystemInfo.graphicsDeviceType}  dedicated build={IsDedicatedBuild}");

            startTime = Time.realtimeSinceStartup;
            if (!nm.StartServer())
            {
                Log("StartServer BAŞARISIZ. Port başka bir program tarafından kullanılıyor olabilir.");
                Application.Quit(1);
            }
        }

        void Update()
        {
            if (!isServerProcess || nm == null || !nm.IsServer) return;

            // Her 5 saniyede bir durum satırı: sunucunun "nabzı"
            frames++;
            float now = Time.realtimeSinceStartup;
            if (now >= nextReport)
            {
                float fps = frames / Mathf.Max(0.001f, now - (nextReport - 5f));
                if (nextReport > 0)
                    Log($"Çalışıyor {now - startTime:F0} sn | kare/sn={fps:F0} | oyuncu={nm.ConnectedClientsIds.Count} | " +
                        $"C# bellek={GC.GetTotalMemory(false) / (1024 * 1024)} MB");
                frames = 0;
                nextReport = now + 5f;
            }
        }

        // ---------- Sunucu muyum? ----------

        static bool IsDedicatedBuild
        {
            get
            {
#if UNITY_SERVER
                return true;  // Build Profile: "Windows/Linux Dedicated Server" ile alınan build
#else
                return false;
#endif
            }
        }

        static bool IsServerProcess() =>
            IsDedicatedBuild || Application.isBatchMode || HasArg("-server");

        static bool HasArg(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        static void Log(string m) => Debug.Log($"[SERVER {DateTime.Now:HH:mm:ss}] {m}");
    }
}
