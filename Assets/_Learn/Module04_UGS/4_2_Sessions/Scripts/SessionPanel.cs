using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Learn.Module04
{
    // Ders 4.2: Lobby / Sessions. Oda kur, odaları listele, tıklayıp katıl.
    //
    // 4.1'de her şeyi elle yaptık: Relay'de yer ayırt, kod al, transport'a ver, StartHost.
    // Sessions API bunları TEK çağrıda yapıyor ve üstüne bir "lobi" ekliyor:
    //   - Oda Unity'nin Lobby servisinde bir kayıt olur: adı, kaç kişi, kimler var.
    //   - Herkes oda listesini sorgulayabilir (QuerySessionsAsync) ve birine tıklayıp girebilir.
    //   - .WithRelayNetwork() derseniz oda kurulunca Relay ayarlanır ve NetworkManager.StartHost KENDİLİĞİNDEN çağrılır.
    //     Katılanda da StartClient kendiliğinden çağrılır.
    //
    // İki katman var, karıştırma:
    //   Lobi (session)  = odanın "ilan panosu": isim, oyuncu listesi, özellikler. HTTP ile, birkaç saniyede bir güncellenir.
    //   NGO bağlantısı  = oyunun kendisi: hareket, RPC, NetworkVariable. Relay üzerinden, anlık.
    public class SessionPanel : MonoBehaviour
    {
        const int MaxPlayers = 4;
        const string NameKey = "name"; // oyuncu adını oyuncu özelliği (player property) olarak saklıyoruz

        NetworkManager nm;
        ISession session;                       // içinde olduğumuz oda (yoksa null)
        IList<ISessionInfo> rooms = new List<ISessionInfo>();

        string status = "Başlıyor...";
        string playerName = "";
        string roomName = "";
        string codeInput = "";
        bool privateRoom;
        bool signedIn, busy;
        Vector2 scroll;

        async void Start()
        {
            nm = NetworkManager.Singleton;
            nm.OnClientConnectedCallback += id => Log($"NGO: bağlandı id={id}");
            nm.OnClientDisconnectCallback += id => Log($"NGO: bağlantı koptu id={id}");

            try
            {
                status = "Unity Gaming Services'e bağlanılıyor...";
                // 4.1'deki gibi: Multiplayer Play Mode'da her pencere ayrı anonim oyuncu olsun.
                string profile = "p" + (Application.dataPath.GetHashCode() & 0x7fffffff).ToString("x8");
                await UnityServices.InitializeAsync(new InitializationOptions().SetProfile(profile));
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                signedIn = true;
                playerName = "Oyuncu" + AuthenticationService.Instance.PlayerId.Substring(0, 4);
                roomName = playerName + " odası";
                status = "Giriş yapıldı. Oda kur ya da listeyi yenile.";
                await RefreshRooms();
            }
            catch (Exception e)
            {
                status = "GİRİŞ HATASI: " + e.Message;
                Debug.LogError("[4.2] " + e);
            }
        }

        // ---------- Oda kur ----------

        async void CreateRoom()
        {
            await Run("Oda kuruluyor...", async () =>
            {
                var options = new SessionOptions
                {
                    Name = roomName,
                    MaxPlayers = MaxPlayers,
                    IsPrivate = privateRoom,     // gizli oda listede görünmez, sadece kodla girilir
                    PlayerProperties = MyProperties(),
                }.WithRelayNetwork();           // Relay + NetworkManager.StartHost kendiliğinden

                Use(await MultiplayerService.Instance.CreateSessionAsync(options));
                status = $"Oda kuruldu. NGO: {(nm.IsHost ? "Host" : "?")}";
            });
        }

        // ---------- Listele ve katıl ----------

        Task RefreshRooms() => Run("Odalar sorgulanıyor...", async () =>
        {
            var result = await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions());
            rooms = result.Sessions;
            status = $"{rooms.Count} oda bulundu.";
        });

        async void JoinById(ISessionInfo info)
        {
            await Run($"'{info.Name}' odasına giriliyor...", async () =>
            {
                Use(await MultiplayerService.Instance.JoinSessionByIdAsync(info.Id,
                    new JoinSessionOptions { PlayerProperties = MyProperties() })); // StartClient kendiliğinden
                status = "Odaya girildi.";
            });
        }

        async void JoinByCode(string code)
        {
            await Run($"'{code}' koduyla giriliyor...", async () =>
            {
                Use(await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant(),
                    new JoinSessionOptions { PlayerProperties = MyProperties() }));
                status = "Odaya girildi.";
            });
        }

        // ---------- Ayrıl ----------

        async void Leave()
        {
            // DOĞRU yol: LeaveAsync. Hem lobiden çıkar (oyuncu listesinden silinir) hem NGO'yu kapatır.
            // Host ayrılırsa oda silinir, içerdekiler de düşer.
            await Run("Odadan çıkılıyor...", async () =>
            {
                await session.LeaveAsync();
                Forget();
                status = "Odadan çıkıldı.";
                await RefreshRooms();
            });
        }

        void WrongLeave()
        {
            // KIR: sadece NGO'yu kapat, lobiye haber verme.
            // Oyun bağlantısı biter ama lobi kaydı yaşamaya devam eder: oda listede DOLU görünür, içinde "hayalet" oyuncu kalır.
            Log("KIR: LeaveAsync yerine NetworkManager.Shutdown çağrıldı. Lobi bundan habersiz.");
            nm.Shutdown();
            status = "KIR: NGO kapandı ama lobide hâlâ kayıtlısın. Diğer pencerede listeyi yenile.";
        }

        // ---------- Yardımcılar ----------

        Dictionary<string, PlayerProperty> MyProperties() => new Dictionary<string, PlayerProperty>
        {
            // Public: odanın dışından da okunabilir. Member: sadece odadakiler. Private: sadece sen.
            { NameKey, new PlayerProperty(playerName, VisibilityPropertyOptions.Member) }
        };

        void Use(ISession s)
        {
            session = s;
            session.PlayerJoined += id => Log($"Lobi: oyuncu katıldı {Short(id)}");
            session.PlayerHasLeft += id => Log($"Lobi: oyuncu ayrıldı {Short(id)}");
            session.RemovedFromSession += () => { Log("Lobi: odadan çıkarıldın (ya da oda silindi)."); Forget(); };
            session.Deleted += () => { Log("Lobi: oda silindi."); Forget(); };
            Log($"Odadasın: '{session.Name}'  kod={session.Code}  id={Short(session.Id)}  host mu={session.IsHost}");
        }

        void Forget()
        {
            session = null;
            status = "Odada değilsin.";
        }

        async Task Run(string what, Func<Task> action)
        {
            busy = true;
            status = what;
            try { await action(); }
            catch (Exception e)
            {
                status = "HATA: " + e.Message;
                Debug.LogWarning("[4.2] " + e);
            }
            finally { busy = false; }
        }

        static string Short(string id) => id != null && id.Length > 6 ? id.Substring(0, 6) : id;
        static void Log(string m) => Debug.Log($"[4.2] {m}");

        // ---------- Ekran ----------

        void OnGUI()
        {
            if (nm == null) return;
            GUILayout.BeginArea(new Rect(10, 10, 440, 560), GUI.skin.box);
            GUILayout.Label("4.2 – Lobby / Sessions");
            GUILayout.Label(status);
            GUI.enabled = signedIn && !busy;

            if (session == null) DrawLobby();
            else DrawRoom();

            GUI.enabled = true;
            GUILayout.EndArea();
        }

        void DrawLobby()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Adın:", GUILayout.Width(60));
            playerName = GUILayout.TextField(playerName, 16);
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Oda adı:", GUILayout.Width(60));
            roomName = GUILayout.TextField(roomName, 24);
            GUILayout.EndHorizontal();
            privateRoom = GUILayout.Toggle(privateRoom, " Gizli oda (listede görünmez, sadece kodla)");
            if (GUILayout.Button("Oda kur")) CreateRoom();

            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Açık odalar ({rooms.Count})");
            if (GUILayout.Button("Listeyi yenile", GUILayout.Width(110))) _ = RefreshRooms();
            GUILayout.EndHorizontal();

            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(170));
            if (rooms.Count == 0) GUILayout.Label("  (oda yok)");
            foreach (var r in rooms)
            {
                int inside = r.MaxPlayers - r.AvailableSlots;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{r.Name}   {inside}/{r.MaxPlayers}");
                bool full = r.AvailableSlots <= 0;
                if (GUILayout.Button(full ? "Dolu" : "Katıl", GUILayout.Width(60)) && !full) JoinById(r);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Kod:", GUILayout.Width(35));
            codeInput = GUILayout.TextField(codeInput, 10, GUILayout.Width(110));
            if (GUILayout.Button("Paste", GUILayout.Width(55))) codeInput = GUIUtility.systemCopyBuffer;
            if (GUILayout.Button("Kodla katıl")) JoinByCode(codeInput);
            GUILayout.EndHorizontal();
        }

        void DrawRoom()
        {
            var big = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            GUILayout.Label($"Oda: {session.Name}", big);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Kod: {session.Code}   {(session.IsPrivate ? "(gizli)" : "(listede)")}");
            if (GUILayout.Button("Kodu kopyala", GUILayout.Width(110))) GUIUtility.systemCopyBuffer = session.Code;
            GUILayout.EndHorizontal();

            // Lobi katmanı: kim var? (Lobby servisinden)
            GUILayout.Label($"LOBİ – oyuncular {session.PlayerCount}/{session.MaxPlayers}:");
            foreach (var p in session.Players)
            {
                string name = p.Properties.TryGetValue(NameKey, out var prop) ? prop.Value : "?";
                string tags = (p.Id == session.Host ? " [HOST]" : "") + (p.Id == session.CurrentPlayer.Id ? " (sen)" : "");
                GUILayout.Label($"   • {name}{tags}");
            }

            // NGO katmanı: oyun bağlantısı
            string role = nm.IsHost ? "Host" : nm.IsServer ? "Server" : nm.IsConnectedClient ? "Client" : nm.IsClient ? "Client (bağlanıyor...)" : "KAPALI";
            GUILayout.Label($"NGO – rol: {role}" + (nm.IsServer ? $"   bağlı: {nm.ConnectedClientsIds.Count}" : ""));

            GUILayout.Space(6);
            if (GUILayout.Button("Odadan çık (LeaveAsync)")) Leave();
            if (GUILayout.Button("KIR: sadece NetworkManager.Shutdown")) WrongLeave();
        }
    }
}
