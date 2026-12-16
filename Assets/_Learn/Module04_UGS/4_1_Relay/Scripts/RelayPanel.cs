using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace Learn.Module04
{
    // Ders 4.1: Relay. Port açmadan, IP bilmeden internetten bağlanmak.
    //
    // Şimdiye kadar client 127.0.0.1'e (kendi bilgisayarına) bağlanıyordu. İnternette bu işlemez:
    //   - Arkadaşının IP'sini bilmen gerekir.
    //   - Evdeki modem dışarıdan gelen bağlantıyı içeri almaz (port açmak gerekir).
    // Relay: Unity'nin internetteki bir sunucusu ortada "postacı" olur. Host da client da DIŞARIYA bağlanır
    // (modem buna izin verir), Relay paketleri birinden diğerine taşır.
    //
    //   1. UGS'ye giriş:  UnityServices.InitializeAsync + anonim giriş (Relay kimin istediğini bilmek ister)
    //   2. Host:          CreateAllocationAsync → Relay'de yer ayırt → GetJoinCodeAsync → 6 harflik kod
    //                     transport.SetRelayServerData(...) → StartHost
    //   3. Client:        JoinAllocationAsync(kod) → transport.SetRelayServerData(...) → StartClient
    //
    // NGO'nun geri kalanı HİÇ değişmiyor: RPC, NetworkVariable, spawn... hepsi aynı. Sadece paketlerin yolu değişti.
    public class RelayPanel : MonoBehaviour
    {
        const int MaxClients = 3;            // host hariç kaç kişi katılabilir
        const string Protocol = "dtls";      // şifreli UDP

        NetworkManager nm;
        UnityTransport transport;

        string status = "Başlıyor...";
        string joinCode = "";
        string codeInput = "";
        string relayInfo = "";
        bool signedIn, busy;
        bool forgetRelayData; // [Kır] client Relay verisini transport'a vermeyi unutur
        float connectStart;

        async void Start()
        {
            nm = NetworkManager.Singleton;
            transport = (UnityTransport)nm.NetworkConfig.NetworkTransport;
            nm.OnClientConnectedCallback += id => Log($"Bağlandı: id={id}");
            nm.OnClientDisconnectCallback += id => Log($"Bağlantı koptu: id={id}  sebep='{nm.DisconnectReason}'");
            await SignIn();
        }

        // ---------- 1. UGS'ye giriş ----------

        async Task SignIn()
        {
            try
            {
                status = "Unity Gaming Services'e bağlanılıyor...";
                // Multiplayer Play Mode'da her pencere AYRI bir oyuncu olsun diye her pencereye ayrı profil.
                // (Aynı profil = aynı anonim hesap. Gerçek oyunda her bilgisayar zaten ayrı.)
                string profile = "p" + (Application.dataPath.GetHashCode() & 0x7fffffff).ToString("x8");
                await UnityServices.InitializeAsync(new InitializationOptions().SetProfile(profile));

                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                signedIn = true;
                status = $"Giriş yapıldı. Oyuncu kimliği: {AuthenticationService.Instance.PlayerId}";
                Log(status);
            }
            catch (Exception e)
            {
                status = "GİRİŞ HATASI: " + e.Message;
                Debug.LogError("[4.1] " + e);
            }
        }

        // ---------- 2. Host: yer ayırt, kod al, başla ----------

        async void HostWithRelay()
        {
            busy = true;
            try
            {
                status = "Relay'de yer ayırtılıyor...";
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxClients);
                joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                transport.SetRelayServerData(allocation.ToRelayServerData(Protocol));
                relayInfo = $"Relay sunucusu: {allocation.RelayServer.IpV4}:{allocation.RelayServer.Port}  bölge: {allocation.Region}";

                if (!nm.StartHost())
                {
                    joinCode = "";
                    status = "StartHost BAŞARISIZ. Relay'den yer alındı ama transport açılamadı. Console'daki kırmızı hataya bak.";
                    return;
                }
                status = "Host başladı. Kodu arkadaşına ver.";
                Log($"Host Relay ile başladı. Katılma kodu: {joinCode}  ({relayInfo})");
            }
            catch (Exception e)
            {
                status = "HOST HATASI: " + e.Message;
                Debug.LogError("[4.1] " + e);
            }
            finally { busy = false; }
        }

        // ---------- 3. Client: kodla katıl ----------

        async void JoinWithRelay(string code)
        {
            busy = true;
            try
            {
                code = code.Trim().ToUpperInvariant();
                status = $"'{code}' koduyla Relay'e katılınıyor...";
                JoinAllocation join = await RelayService.Instance.JoinAllocationAsync(code);
                relayInfo = $"Relay sunucusu: {join.RelayServer.IpV4}:{join.RelayServer.Port}  bölge: {join.Region}";

                if (forgetRelayData)
                {
                    // KIR: Relay'den yer aldık ama transport'a söylemedik. Transport düz adreste kalır (127.0.0.1).
                    // (SetConnectionData transport'u "Relay'siz" moda geri alır; önceki denemeden kalan Relay ayarı silinsin diye.)
                    transport.SetConnectionData("127.0.0.1", 7777);
                    Log($"KIR: Relay verisi transport'a verilmedi. Client {transport.ConnectionData.Address}:{transport.ConnectionData.Port} adresini deneyecek.");
                }
                else
                {
                    transport.SetRelayServerData(join.ToRelayServerData(Protocol));
                }

                connectStart = Time.realtimeSinceStartup;
                if (!nm.StartClient())
                {
                    status = "StartClient BAŞARISIZ. Relay'e katılındı ama transport açılamadı. Console'daki kırmızı hataya bak.";
                    return;
                }
                status = "Client başladı, bağlanıyor...";
            }
            catch (RelayServiceException e) when (e.Reason == RelayExceptionReason.JoinCodeNotFound)
            {
                status = $"KOD BULUNAMADI: '{code}'. Kodu doğru yazdın mı? Host hâlâ açık mı?";
                Debug.LogWarning("[4.1] " + status);
            }
            catch (Exception e)
            {
                status = "KATILMA HATASI: " + e.Message;
                Debug.LogError("[4.1] " + e);
            }
            finally { busy = false; }
        }

        // ---------- Ekran ----------

        void OnGUI()
        {
            if (nm == null) return;
            GUILayout.BeginArea(new Rect(10, 10, 420, 400), GUI.skin.box);
            GUILayout.Label("4.1 – Relay");
            GUILayout.Label(status);

            bool networkOff = !nm.IsClient && !nm.IsServer;
            if (networkOff)
            {
                GUI.enabled = signedIn && !busy;
                if (GUILayout.Button("Host (Relay)")) HostWithRelay();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Kod:", GUILayout.Width(35));
                codeInput = GUILayout.TextField(codeInput, 10, GUILayout.Width(120));
                if (GUILayout.Button("Paste", GUILayout.Width(55))) codeInput = GUIUtility.systemCopyBuffer;
                if (GUILayout.Button("Client (Relay) – katıl")) JoinWithRelay(codeInput);
                GUILayout.EndHorizontal();

                GUILayout.Space(6);
                forgetRelayData = GUILayout.Toggle(forgetRelayData, " KIR: client Relay verisini transport'a vermeyi unutsun");
                if (GUILayout.Button("KIR: yanlış kodla katıl (XXXXXX)")) JoinWithRelay("XXXXXX");
                GUI.enabled = true;
            }
            else
            {
                string role = nm.IsHost ? "Host" : nm.IsServer ? "Server" : "Client";
                GUILayout.Label($"Rol: {role}   LocalClientId: {nm.LocalClientId}");

                if (nm.IsHost && joinCode != "")
                {
                    var big = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
                    GUILayout.Label($"Katılma kodu: {joinCode}", big);
                    if (GUILayout.Button("Kodu kopyala")) GUIUtility.systemCopyBuffer = joinCode;
                }

                if (relayInfo != "") GUILayout.Label(relayInfo);
                GUILayout.Label($"Transport'un kullandığı adres: {transport.ConnectionData.Address}:{transport.ConnectionData.Port}");

                if (nm.IsClient && !nm.IsConnectedClient)
                    GUILayout.Label($"Bağlanıyor... {Time.realtimeSinceStartup - connectStart:F1} sn");

                if (nm.IsServer)
                    GUILayout.Label($"Bağlı oyuncu: {nm.ConnectedClientsIds.Count}");
                else if (nm.IsConnectedClient)
                    GUILayout.Label($"Ping (RTT): {transport.GetCurrentRtt(NetworkManager.ServerClientId)} ms");

                if (GUILayout.Button("Shutdown"))
                {
                    nm.Shutdown();
                    joinCode = relayInfo = "";
                    status = "Kapatıldı.";
                }
            }

            GUILayout.EndArea();
        }

        static void Log(string message) => Debug.Log($"[4.1] {message}");
    }
}
