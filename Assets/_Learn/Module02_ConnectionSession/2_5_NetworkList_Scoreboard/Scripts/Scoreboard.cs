using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module02
{
    // Ders 2.5: Skor tablosu. Sahnede duran (in-scene placed) bir NetworkObject üzerinde.
    //
    // Akış:
    //   Oyuncu bağlanır  → sunucu Scores.Add(satır)        → herkeste OnListChanged(Add)
    //   Oyuncu parayı alır → sunucu Scores[i] = yeni satır  → herkeste OnListChanged(Value)
    //   Oyuncu çıkar     → sunucu Scores.RemoveAt(i)       → herkeste OnListChanged(RemoveAt)
    //
    // Liste sadece DEĞİŞİKLİKLERİ gönderir (hangi satır, ne oldu), her seferinde bütün listeyi değil.
    // Sonradan katılan oyuncu ise listenin tamamını spawn ile alır ve bunun için OnListChanged ÇAĞRILMAZ.
    public class Scoreboard : NetworkBehaviour
    {
        // NetworkList burada, alanın tanımında oluşturulmalı (OnNetworkSpawn'da değil).
        // Varsayılan izinler: herkes okur, sadece sunucu yazar.
        public NetworkList<ScoreEntry> Scores = new NetworkList<ScoreEntry>();

        // Paranın yeri. Sadece sunucu yazar.
        public NetworkVariable<Vector3> CoinPos = new NetworkVariable<Vector3>(new Vector3(0f, 0.5f, 2f));

        [SerializeField] Transform coin;
        [SerializeField] float pickupDistance = 0.9f;
        [SerializeField] float area = 4f;

        // KIR için: sadece OnListChanged olaylarıyla kurulan yerel kopya.
        readonly List<ScoreEntry> eventCopy = new List<ScoreEntry>();
        bool showEventCopy;

        // Ekranda son olaylar
        readonly List<string> eventLog = new List<string>();
        string lastInfo = "";

        // ---------- Spawn / Despawn ----------

        public override void OnNetworkSpawn()
        {
            Scores.OnListChanged += OnScoresChanged;
            eventCopy.Clear();
            eventLog.Clear();
            lastInfo = "";

            Debug.Log($"[2.5] Spawn: Scores.Count = {Scores.Count} (sonradan katılan client'ta bu satırlar OnListChanged olmadan geldi)");

            if (IsServer)
            {
                // Sahnedeki nesne oturumlar arasında yok olmaz. Önceki host oturumundan satır kaldıysa temizle.
                if (Scores.Count > 0) Scores.Clear();

                NetworkManager.OnClientConnectedCallback += OnClientConnected;
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
                foreach (ulong id in NetworkManager.ConnectedClientsIds)
                    AddPlayer(id);

                CoinPos.Value = RandomCoinPos();
            }
        }

        public override void OnNetworkDespawn()
        {
            Scores.OnListChanged -= OnScoresChanged;
            if (NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
        }

        // ---------- Sunucu: satır ekle / sil / puan ver ----------

        void OnClientConnected(ulong clientId) => AddPlayer(clientId);

        void OnClientDisconnected(ulong clientId)
        {
            if (!IsSpawned) return;
            int i = IndexOf(clientId);
            if (i >= 0) Scores.RemoveAt(i);
        }

        void AddPlayer(ulong clientId)
        {
            if (IndexOf(clientId) >= 0) return; // zaten var (host hem spawn'da hem callback'te gelebilir)
            var entry = new ScoreEntry { ClientId = clientId, Score = 0 };
            entry.Name.CopyFromTruncated($"Oyuncu {clientId}");
            Scores.Add(entry);
        }

        // Satırı ClientId ile bul. Sıra değişebilir, index'i bir yerde saklama.
        int IndexOf(ulong clientId)
        {
            for (int i = 0; i < Scores.Count; i++)
                if (Scores[i].ClientId == clientId) return i;
            return -1;
        }

        void AddPoint(ulong clientId)
        {
            int i = IndexOf(clientId);
            if (i < 0) return;
            // Satır bir struct: kopyasını al, değiştir, geri yaz. Geri yazınca Value olayı gider.
            var entry = Scores[i];
            entry.Score++;
            Scores[i] = entry;
        }

        Vector3 RandomCoinPos() => new Vector3(Random.Range(-area, area), 0.5f, Random.Range(-area, area));

        // ---------- Her kare ----------

        void Update()
        {
            if (!IsSpawned) return;

            // Para herkeste CoinPos'a göre çizilir, döner.
            if (coin != null)
            {
                coin.position = CoinPos.Value;
                coin.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            }

            if (IsServer) CheckPickups();
            HandleKeys();
        }

        // Parayı kimin aldığına SUNUCU karar verir (client "ben aldım" demez).
        void CheckPickups()
        {
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                Vector3 d = client.PlayerObject.transform.position - CoinPos.Value;
                d.y = 0f;
                if (d.magnitude < pickupDistance)
                {
                    AddPoint(client.ClientId);
                    CoinPos.Value = RandomCoinPos();
                    break; // bir karede bir kişi alır
                }
            }
        }

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // KIR: gösterimi değiştir (her pencerede ayrı)
            if (kb.kKey.wasPressedThisFrame)
            {
                showEventCopy = !showEventCopy;
                lastInfo = showEventCopy ? "KIR açık: tablo sadece olaylardan kurulan kopyadan çiziliyor"
                                         : "KIR kapalı: tablo Scores listesinden çiziliyor";
            }

            if (IsServer)
            {
                if (kb.rKey.wasPressedThisFrame) ResetScores();
                if (kb.oKey.wasPressedThisFrame) SortOnServer();
            }
            else if (kb.yKey.wasPressedThisFrame)
            {
                // Deney: client listeye kendisi yazmaya çalışıyor. İzin yok → Console'da kırmızı hata, liste değişmez.
                var fake = new ScoreEntry { ClientId = NetworkManager.LocalClientId, Score = 999 };
                fake.Name.CopyFromTruncated("Hileci");
                Scores.Add(fake);
                lastInfo = $"Client Scores.Add denedi. Scores.Count hâlâ {Scores.Count} (Console'a bak)";
            }
        }

        // [R] Herkesin puanını 0 yap. Zaten 0 olan satır için olay gitmez (Set eşitliğe bakar).
        void ResetScores()
        {
            changesThisCall = 0;
            for (int i = 0; i < Scores.Count; i++)
            {
                var e = Scores[i];
                e.Score = 0;
                Scores[i] = e;
            }
            lastInfo = $"[R] Sıfırlandı: {changesThisCall} Value olayı gitti";
        }

        // [O] Deney: listeyi SUNUCUDA sırala. Yeri değişen her satır ayrı bir Value olayı demek.
        void SortOnServer()
        {
            changesThisCall = 0;
            var sorted = CopyScores().OrderByDescending(e => e.Score).ToArray();
            for (int i = 0; i < sorted.Length; i++)
                Scores[i] = sorted[i];
            lastInfo = $"[O] Sunucuda sıralandı: {changesThisCall} Value olayı gitti";
        }

        int changesThisCall;

        List<ScoreEntry> CopyScores()
        {
            var list = new List<ScoreEntry>(Scores.Count);
            foreach (var e in Scores) list.Add(e);
            return list;
        }

        // ---------- Herkes: liste değişti ----------

        void OnScoresChanged(NetworkListEvent<ScoreEntry> e)
        {
            changesThisCall++;

            string line = e.Type switch
            {
                NetworkListEvent<ScoreEntry>.EventType.Value =>
                    $"Value    [{e.Index}] {e.Value.Name}: {e.PreviousValue.Score} → {e.Value.Score}",
                NetworkListEvent<ScoreEntry>.EventType.Clear => "Clear",
                _ => $"{e.Type,-8} [{e.Index}] {e.Value}",
            };
            AddLog(line);
            Debug.Log($"[2.5] OnListChanged: {line}");

            ApplyToEventCopy(e);
        }

        // KIR: "her şeyi olaylardan kurarım" diyen yerel kopya. Spawn'da gelen satırları hiç görmez.
        void ApplyToEventCopy(NetworkListEvent<ScoreEntry> e)
        {
            int i = e.Index;
            switch (e.Type)
            {
                case NetworkListEvent<ScoreEntry>.EventType.Add:
                    eventCopy.Add(e.Value);
                    return;
                case NetworkListEvent<ScoreEntry>.EventType.Insert:
                    if (i <= eventCopy.Count) { eventCopy.Insert(i, e.Value); return; }
                    break;
                case NetworkListEvent<ScoreEntry>.EventType.RemoveAt:
                case NetworkListEvent<ScoreEntry>.EventType.Remove:
                    if (i < eventCopy.Count) { eventCopy.RemoveAt(i); return; }
                    break;
                case NetworkListEvent<ScoreEntry>.EventType.Value:
                    if (i < eventCopy.Count) { eventCopy[i] = e.Value; return; }
                    break;
                case NetworkListEvent<ScoreEntry>.EventType.Clear:
                    eventCopy.Clear();
                    return;
            }
            string warn = $"Kopya: {e.Type} [{i}] uygulanamadı, kopyada {eventCopy.Count} satır var";
            AddLog("!! " + warn);
            Debug.LogWarning("[2.5] " + warn);
        }

        void AddLog(string line)
        {
            eventLog.Add(line);
            if (eventLog.Count > 8) eventLog.RemoveAt(0);
        }

        // ---------- Ekran ----------

        void OnGUI()
        {
            if (!IsSpawned) return;
            DrawTable();
            DrawEventLog();
        }

        void DrawTable()
        {
            // Satırları KENDİ ekranımız için sıralıyoruz (ağ listesine dokunmadan).
            List<ScoreEntry> rows = showEventCopy ? new List<ScoreEntry>(eventCopy) : CopyScores();
            rows.Sort((a, b) => b.Score.CompareTo(a.Score));

            GUILayout.BeginArea(new Rect(Screen.width - 380, 10, 370, 330), GUI.skin.box);
            GUILayout.Label("2.5 – Skor tablosu (NetworkList)");
            GUILayout.Label(showEventCopy
                ? "<color=#ff7070>Gösterim: KIR – sadece OnListChanged kopyası</color>"
                : "Gösterim: Scores listesi (doğru)", RichLabel);

            for (int i = 0; i < rows.Count; i++)
            {
                string me = rows[i].ClientId == NetworkManager.LocalClientId ? "  ← sen" : "";
                GUILayout.Label($"{i + 1}. {rows[i].Name,-12} {rows[i].Score,3} puan   (id {rows[i].ClientId}){me}");
            }
            if (rows.Count == 0) GUILayout.Label("(boş)");

            GUILayout.Label($"Scores.Count = {Scores.Count}   ·   kopya = {eventCopy.Count} satır");
            if (lastInfo.Length > 0) GUILayout.Label("Son: " + lastInfo);
            GUILayout.Label("WASD: yürü, sarı parayı al");
            GUILayout.Label(IsServer
                ? "[R] skorları sıfırla   [O] listeyi sunucuda sırala"
                : "[Y] listeye client'tan yazmayı dene");
            GUILayout.Label("[K] KIR: tabloyu sadece olaylardan çiz");
            GUILayout.EndArea();
        }

        void DrawEventLog()
        {
            GUILayout.BeginArea(new Rect(Screen.width - 380, Screen.height - 200, 370, 190), GUI.skin.box);
            GUILayout.Label("OnListChanged (bu pencerede, son 8)");
            foreach (var line in eventLog)
                GUILayout.Label(line);
            GUILayout.EndArea();
        }

        GUIStyle richLabel;
        GUIStyle RichLabel => richLabel ??= new GUIStyle(GUI.skin.label) { richText = true };
    }
}
