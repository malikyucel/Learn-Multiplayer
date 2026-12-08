using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module02
{
    // Ders 2.1: Kapıdaki görevli.
    // Bir client bağlanmak istediğinde NGO, oyuncu yaratmadan ÖNCE bu sınıfa sorar:
    //   "Bu kişiyi içeri alayım mı? Alırsam nerede doğsun?"
    //
    // Client tarafında: şifreyi NetworkConfig.ConnectionData'ya koyar (bağlanmadan önce).
    // Sunucu tarafında: ApprovalCheck şifreyi ve oyuncu sayısını kontrol eder, doğma noktası seçer.
    //
    // KIR adımları (sadece Host penceresinde, tuşla aç/kapa):
    //   [1] CreatePlayerObject'i unut  → client bağlanır ama oyuncusu olmaz
    //   [2] Cevap vermeyi unut (Pending) → client ~10 sn bekler, sonra zaman aşımı
    //
    // Not: Bu da ConnectionPanel gibi düz bir MonoBehaviour. Bağlantı ağ nesnesi
    // yaratılmadan önce olur, o yüzden NetworkBehaviour olamaz.
    public class ApprovalGate : MonoBehaviour
    {
        [Header("Sunucu kuralları")]
        [SerializeField] string serverPassword = "1234";
        [SerializeField] int maxPlayers = 2; // host dahil
        [SerializeField] Transform[] spawnPoints;

        [Header("Client")]
        [SerializeField] string clientPassword = "1234"; // client'ın gönderdiği şifre

        // Payload'u client gönderir, yani ona güvenme: aşırı büyük veriyi hiç okuma.
        const int MaxPayloadBytes = 64;

        NetworkManager nm;
        bool breakForgetPlayer; // [1]
        bool breakNoAnswer;     // [2]
        readonly List<string> decisions = new List<string>(); // ekranda son kararlar

        void Start()
        {
            nm = NetworkManager.Singleton;

            // Sunucu/host başlamadan ÖNCE kayıt olmalı. Sadece BİR callback olabilir (= ile atanır, += değil).
            nm.ConnectionApprovalCallback = ApprovalCheck;

            if (!nm.NetworkConfig.ConnectionApproval)
                Debug.LogWarning("[2.1] NetworkManager'da 'Connection Approval' kutusu kapalı! Callback hiç çağrılmaz.");
        }

        void OnDestroy()
        {
            if (nm != null)
                nm.ConnectionApprovalCallback = null;
        }

        // ================= SUNUCUDA çalışır =================
        // Her bağlanma isteğinde bir kez. Host kendisi için de bir kez çağırır (id 0).
        void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request,
                           NetworkManager.ConnectionApprovalResponse response)
        {
            ulong clientId = request.ClientNetworkId;

            // Host kendini reddedemez (NGO zaten izin vermez). Onu direkt kabul et.
            if (clientId == NetworkManager.ServerClientId)
            {
                Approve(response, clientId, "host (kendisi)");
                return;
            }

            // KIR [2]: Pending = true deyip bir daha hiç false yapmamak.
            // Gerçek hayatta: "veritabanına soruyorum..." deyip cevabı hiç gelmeyen kod.
            if (breakNoAnswer)
            {
                response.Pending = true;
                Record($"client {clientId}: CEVAP YOK (Pending = true, hiç bitmeyecek)");
                return;
            }

            // 1) Payload kontrolü: client ne gönderdiyse o. Boş veya çok büyük olabilir.
            byte[] payload = request.Payload ?? new byte[0];
            if (payload.Length > MaxPayloadBytes)
            {
                Reject(response, clientId, "Bağlantı verisi çok büyük.");
                return;
            }
            string password = Encoding.UTF8.GetString(payload);

            // 2) Şifre doğru mu?
            if (password != serverPassword)
            {
                Reject(response, clientId, "Yanlış şifre.");
                return;
            }

            // 3) Yer var mı? (ConnectedClientsIds host'u da içerir. Bekleyen client sayılmaz.)
            if (nm.ConnectedClientsIds.Count >= maxPlayers)
            {
                Reject(response, clientId, $"Sunucu dolu ({maxPlayers}/{maxPlayers}).");
                return;
            }

            Approve(response, clientId, $"şifre='{password}'");
        }

        void Approve(NetworkManager.ConnectionApprovalResponse response, ulong clientId, string note)
        {
            response.Approved = true;

            // KIR [1]: Bunu unutursan bağlantı kabul edilir ama oyuncu yaratılmaz.
            response.CreatePlayerObject = !breakForgetPlayer;

            // Doğma noktası: sıradaki boş nokta. Position/Rotation null kalırsa prefab'ın kendi değeri kullanılır.
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                int index = nm.ConnectedClientsIds.Count % spawnPoints.Length;
                response.Position = spawnPoints[index].position;
                response.Rotation = spawnPoints[index].rotation;
                note += $", doğma noktası {index}";
            }

            // response.PlayerPrefabHash = ...; // istersen her oyuncuya farklı prefab (null = varsayılan)

            if (breakForgetPlayer) note += ", CreatePlayerObject = FALSE";
            Record($"client {clientId}: KABUL ({note})");
        }

        void Reject(NetworkManager.ConnectionApprovalResponse response, ulong clientId, string reason)
        {
            response.Approved = false;
            // Reason client'a gönderilir. Client'ta NetworkManager.DisconnectReason ile okunur.
            response.Reason = reason;
            Record($"client {clientId}: RED ({reason})");
        }

        void Record(string line)
        {
            Debug.Log($"[2.1 Kapı] {line}");
            decisions.Add(line);
            if (decisions.Count > 6) decisions.RemoveAt(0);
        }

        // ================= Kır tuşları (sadece sunucuda anlamlı) =================

        void Update()
        {
            if (nm == null || !nm.IsServer) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) breakForgetPlayer = !breakForgetPlayer;
            if (kb.digit2Key.wasPressedThisFrame) breakNoAnswer = !breakNoAnswer;
        }

        // ================= Panel =================

        void OnGUI()
        {
            if (nm == null) return;

            bool networkOff = !nm.IsClient && !nm.IsServer;

            GUILayout.BeginArea(new Rect(Screen.width - 380, 10, 370, 300), GUI.skin.box);
            GUILayout.Label("2.1 – Connection Approval");

            if (networkOff)
            {
                // Client'ın göndereceği veri. Bağlanmadan ÖNCE ayarlanmalı.
                GUILayout.BeginHorizontal();
                GUILayout.Label("Gönderilecek şifre:", GUILayout.Width(130));
                clientPassword = GUILayout.TextField(clientPassword, GUILayout.Width(150));
                GUILayout.EndHorizontal();
                nm.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(clientPassword);

                GUILayout.Label($"(Sunucunun şifresi: {serverPassword})");
                GUILayout.Label($"Approval kutusu: {(nm.NetworkConfig.ConnectionApproval ? "AÇIK" : "KAPALI")}");
            }
            else if (nm.IsServer)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Maks. oyuncu (host dahil): {maxPlayers}", GUILayout.Width(200));
                if (GUILayout.Button("-", GUILayout.Width(30))) maxPlayers = Mathf.Max(1, maxPlayers - 1);
                if (GUILayout.Button("+", GUILayout.Width(30))) maxPlayers++;
                GUILayout.EndHorizontal();

                GUILayout.Label($"[1] KIR: CreatePlayerObject'i unut: {(breakForgetPlayer ? "AÇIK" : "kapalı")}");
                GUILayout.Label($"[2] KIR: cevap verme (Pending): {(breakNoAnswer ? "AÇIK" : "kapalı")}");

                GUILayout.Label("Son kararlar:");
                foreach (var line in decisions) GUILayout.Label("• " + line);
            }
            else
            {
                GUILayout.Label("Client: kapıdaki görevli sunucuda çalışır.");
                GUILayout.Label("Reddedilirsen sebebi Console'da (reason='...').");
            }

            GUILayout.EndArea();
        }
    }
}
