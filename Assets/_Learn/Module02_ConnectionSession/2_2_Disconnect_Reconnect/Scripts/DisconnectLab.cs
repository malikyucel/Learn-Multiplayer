using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module02
{
    // Ders 2.2: Bağlantı kopması ve yeniden bağlanma.
    //
    // SUNUCU (host penceresi):
    //   - Kim geldi, kim gitti, NEDEN gitti? (OnConnectionEvent + DisconnectReason)
    //   - [At] butonu: DisconnectClient(id, sebep)  → client gider, sebebi bilir
    //   - [Yasakla] butonu: at + anahtarını kara listeye yaz → approval bir daha almaz
    //   - Her client'ın kalıcı ANAHTARI var: id her girişte değişir, anahtar değişmez.
    //
    // CLIENT (virtual player):
    //   - Bağlantı kendiliğinden koparsa (host kapandı, internet gitti) birkaç kez TEKRAR DENER.
    //   - Sunucu BİLEREK attıysa (At / Yasakla) ya da kendin çıktıysan tekrar DENEMEZ.
    //     (Host kapanınca da NGO bir sebep yollar: "Disconnected due to host shutting down." Bu bilerek atılmak değil, deneriz.)
    //   - [R] KIR: kopar kopmaz, beklemeden StartClient() çağır.
    public class DisconnectLab : MonoBehaviour
    {
        [SerializeField] Transform[] spawnPoints;
        [SerializeField] int maxRetries = 5;     // client en fazla kaç kez yeniden denesin
        [SerializeField] float retryDelay = 2f;  // her denemeden önce kaç saniye beklesin

        // Sunucunun BİLEREK attığı sebepler. Aynı script hem sunucuda hem client'ta çalıştığı için
        // iki taraf da bu listeyi bilir. Client bu sebeplerden biriyle gönderildiyse geri dönmez.
        const string KickReason = "Host seni attı.";
        const string BanReason = "Yasaklandın.";
        const string BannedReason = "Yasaklısın.";

        NetworkManager nm;

        // Bu oyun penceresinin kalıcı anahtarı. Play süresince değişmez, yeniden bağlanınca da aynı kalır.
        // (Gerçek oyunda: giriş servisindeki Player ID ya da diske kaydedilmiş bir değer.)
        string myKey;

        // ---- Sunucu tarafı ----
        readonly Dictionary<string, int> joinCount = new Dictionary<string, int>(); // anahtar → kaç kez girdi
        readonly Dictionary<ulong, string> keyOfClient = new Dictionary<ulong, string>(); // id → anahtar
        readonly HashSet<string> banned = new HashSet<string>(); // yasaklı anahtarlar

        // ---- Client tarafı ----
        int attempt;          // şu ana kadar kaç kez yeniden denedik
        bool reconnecting;    // şu an yeniden bağlanma döngüsünde miyiz
        string status = "";
        bool breakInstantRetry; // [R]

        readonly List<string> log = new List<string>();

        void Awake()
        {
            myKey = System.Guid.NewGuid().ToString("N").Substring(0, 4).ToUpper();
        }

        void Start()
        {
            nm = NetworkManager.Singleton;

            // 2.1'den: kapı görevlisi. Burada anahtara bakıp yasaklıyı içeri almayacak.
            nm.ConnectionApprovalCallback = ApprovalCheck;

            // Tek bir olayla bağlanma ve kopmaların hepsini dinle.
            // (OnClientConnectedCallback / OnClientDisconnectCallback'in yenisi.)
            nm.OnConnectionEvent += OnConnectionEvent;

            // Client bağlanırken anahtarını gönderir. Her StartClient'ta aynı veri gider.
            nm.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(myKey);
        }

        void OnDestroy()
        {
            if (nm == null) return;
            nm.ConnectionApprovalCallback = null;
            nm.OnConnectionEvent -= OnConnectionEvent;
        }

        // ======================= SUNUCU: kapı =======================

        void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request,
                           NetworkManager.ConnectionApprovalResponse response)
        {
            ulong clientId = request.ClientNetworkId;
            string key = Encoding.UTF8.GetString(request.Payload ?? new byte[0]);

            if (clientId != NetworkManager.ServerClientId && banned.Contains(key))
            {
                response.Approved = false;
                response.Reason = BannedReason;
                Record($"client {clientId} (anahtar {key}): RED, yasaklı");
                return;
            }

            joinCount.TryGetValue(key, out int count);
            count++;
            joinCount[key] = count;
            keyOfClient[clientId] = key;

            response.Approved = true;
            response.CreatePlayerObject = true;
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform point = spawnPoints[nm.ConnectedClientsIds.Count % spawnPoints.Length];
                response.Position = point.position;
                response.Rotation = point.rotation;
            }

            string welcome = count == 1 ? "ilk giriş" : $"{count}. giriş, TEKRAR HOŞ GELDİN";
            Record($"client {clientId} = anahtar {key} ({welcome})");
        }

        // ======================= HERKES: bağlantı olayları =======================

        void OnConnectionEvent(NetworkManager manager, ConnectionEventData data)
        {
            switch (data.EventType)
            {
                case ConnectionEvent.ClientConnected:
                    if (nm.IsServer)
                    {
                        Record($"BAĞLANDI: client {data.ClientId}");
                    }
                    else
                    {
                        // Yeniden bağlanma başarılı: sayaçları sıfırla.
                        Record($"Bağlandım. Yeni id'm: {data.ClientId} (anahtarım hâlâ {myKey})");
                        attempt = 0;
                        reconnecting = false;
                        status = "";
                    }
                    break;

                case ConnectionEvent.ClientDisconnected:
                    // DİKKAT: DisconnectReason'ı HEMEN oku. Callback bittikten sonra silinebilir.
                    string reason = nm.DisconnectReason;
                    var transportEvent = nm.NetworkConfig.NetworkTransport.DisconnectEvent;

                    if (nm.IsServer)
                    {
                        keyOfClient.TryGetValue(data.ClientId, out string key);
                        keyOfClient.Remove(data.ClientId);
                        Record($"AYRILDI: client {data.ClientId} (anahtar {key}) | olay: {transportEvent} | sebep: {Short(reason)}");
                    }
                    else
                    {
                        Record($"Bağlantım koptu | olay: {transportEvent} | sebep: {Short(reason)}");
                        DecideReconnect(reason, transportEvent);
                    }
                    break;
            }
        }

        // ======================= CLIENT: tekrar denemeli miyim? =======================

        void DecideReconnect(string reason, NetworkTransport.DisconnectEvents transportEvent)
        {
            // 1) Kendim çıktım (Shutdown butonu): NGO zaten kapanıyor. Geri dönmek istemiyorum.
            if (nm.ShutdownInProgress || transportEvent == NetworkTransport.DisconnectEvents.TransportShutdown)
            {
                Record("Kendim çıktım → tekrar DENEMİYORUM.");
                ResetRetry();
                return;
            }

            // 2) Sunucu beni BİLEREK gönderdi (atıldım / yasaklandım): geri dönmemeliyim.
            //    Tekrar denersem aynı cevabı alırım ya da sunucuyu rahatsız ederim.
            if (KickedOnPurpose(reason))
            {
                Record($"Bilerek gönderildim ('{reason}') → tekrar DENEMİYORUM.");
                ResetRetry();
                return;
            }

            // 3) Bilerek gönderilmedim: host kapandı, internet gitti, sunucuya ulaşılamadı...
            if (breakInstantRetry)
            {
                // KIR: NGO hâlâ kapanma aşamasında. Şu an IsListening = true, yeni başlatmayı reddeder.
                bool started = nm.StartClient();
                Record($"KIR: beklemeden StartClient() → {started}  (IsListening={nm.IsListening})");
                status = started ? "" : "StartClient() reddedildi! Console'daki uyarıya bak.";
                return;
            }

            if (attempt >= maxRetries)
            {
                Record($"{maxRetries} deneme bitti → VAZGEÇTİM.");
                status = "Vazgeçildi. Elle Client'a basabilirsin.";
                ResetRetry();
                return;
            }

            StartCoroutine(Reconnect());
        }

        IEnumerator Reconnect()
        {
            reconnecting = true;
            attempt++;

            // NGO'nun eski bağlantıyı tamamen kapatmasını bekle. Bu olmadan StartClient reddedilir (bkz. Kır).
            status = "NGO kapanıyor, bekleniyor...";
            while (nm.IsListening || nm.ShutdownInProgress)
                yield return null;

            // Hemen yüklenme, biraz bekle. (Sunucu yeniden açılıyor olabilir.)
            for (float t = retryDelay; t > 0f; t -= Time.unscaledDeltaTime)
            {
                status = $"Yeniden deneme {attempt}/{maxRetries}: {t:F1} sn sonra";
                yield return null;
            }

            // Beklerken elle Client'a basıldıysa ikinci kez başlatma.
            if (nm.IsListening) { ResetRetry(); status = ""; yield break; }

            status = $"Deneme {attempt}/{maxRetries}: bağlanılıyor...";
            bool started = nm.StartClient();
            Record($"Deneme {attempt}/{maxRetries}: StartClient() → {started}");
            // Başarılı olursa ClientConnected gelir. Ulaşamazsa yine ClientDisconnected gelir
            // ve DecideReconnect bir sonraki denemeyi başlatır.
        }

        void ResetRetry()
        {
            attempt = 0;
            reconnecting = false;
        }

        // Sebep, sunucunun bilerek gönderdiği sebeplerden biri mi?
        static bool KickedOnPurpose(string reason) =>
            reason == KickReason || reason == BanReason || reason == BannedReason;

        // ======================= SUNUCU: at / yasakla =======================

        void Kick(ulong clientId)
        {
            // Sebep client'a gider ve orada NetworkManager.DisconnectReason olur.
            nm.DisconnectClient(clientId, KickReason);
            Record($"client {clientId} ATILDI");
        }

        void Ban(ulong clientId)
        {
            if (keyOfClient.TryGetValue(clientId, out string key))
                banned.Add(key);
            nm.DisconnectClient(clientId, BanReason);
            Record($"client {clientId} YASAKLANDI (anahtar {key})");
        }

        // ======================= Kır tuşu =======================

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || nm == null) return;
            if (nm.IsServer) return; // Kır adımı client'a ait

            if (kb.rKey.wasPressedThisFrame) breakInstantRetry = !breakInstantRetry;
        }

        // ======================= Panel =======================

        void OnGUI()
        {
            if (nm == null) return;

            GUILayout.BeginArea(new Rect(Screen.width - 430, 10, 420, 420), GUI.skin.box);
            GUILayout.Label("2.2 – Bağlantı Kopması ve Yeniden Bağlanma");
            GUILayout.Label($"Anahtarım: {myKey}" + (nm.IsConnectedClient ? $"    id'm: {nm.LocalClientId}" : ""));

            if (nm.IsServer)
            {
                GUILayout.Label("Bağlı client'lar:");
                // Kopya alıyoruz: DisconnectClient listeyi değiştirebilir.
                foreach (ulong id in nm.ConnectedClientsIds.ToArray())
                {
                    if (id == NetworkManager.ServerClientId) continue;
                    keyOfClient.TryGetValue(id, out string key);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"client {id} (anahtar {key})", GUILayout.Width(200));
                    if (GUILayout.Button("At", GUILayout.Width(60))) Kick(id);
                    if (GUILayout.Button("Yasakla", GUILayout.Width(80))) Ban(id);
                    GUILayout.EndHorizontal();
                }
                if (banned.Count > 0)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"Yasaklılar: {string.Join(", ", banned)}", GUILayout.Width(260));
                    if (GUILayout.Button("Temizle", GUILayout.Width(80))) banned.Clear();
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label($"[R] KIR: beklemeden yeniden bağlan: {(breakInstantRetry ? "AÇIK" : "kapalı")}");
                if (reconnecting || status.Length > 0) GUILayout.Label(status);
            }

            GUILayout.Label("Olaylar:");
            foreach (var line in log) GUILayout.Label("• " + line);
            GUILayout.EndArea();
        }

        void Record(string line)
        {
            Debug.Log($"[2.2] {line}");
            log.Add(line);
            if (log.Count > 7) log.RemoveAt(0);
        }

        // NGO'nun uzun sebep metnini panelde kısalt (tamamı Console'da).
        static string Short(string text)
        {
            if (string.IsNullOrEmpty(text)) return "(yok)";
            return text.Length > 70 ? text.Substring(0, 70) + "..." : text;
        }
    }
}
