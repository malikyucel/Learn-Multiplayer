# 1.1 – NetworkManager ve Başlatma Modları: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "NetworkManager component tam olarak nedir? Parametreleri ve görevleri neler?"

NetworkManager, sahnedeki **tek ağ patronu**. Sahnede sadece bir tane olur ve her yerden `NetworkManager.Singleton` ile ulaşılır. Kendisi bir ağ nesnesi değildir (NetworkObject değildir). Ağı **çalıştıran motordur**.

### Görevleri
| Görev | Ne yapar? | İlgili API / ders |
|---|---|---|
| Oturumu başlatır, kapatır | Host / Server / Client olur, oturumu kapatır | `StartHost()`, `StartServer()`, `StartClient()`, `Shutdown()` (1.1) |
| Bağlantıları yönetir | Kim bağlandı, kim ayrıldı, kim kabul edilir | `OnClientConnectedCallback`, `OnClientDisconnectCallback`, `ConnectedClientsIds`, `ConnectionApprovalCallback` (1.1, 2.1) |
| Oyuncu nesnesini doğurur | Her bağlanan client için Player Prefab'ı spawn eder | `PlayerPrefab` (1.4) |
| Ağ nesnelerini takip eder | Hangi NetworkObject spawn edildi, kimin sahibi | `SpawnManager` (1.3, 1.7) |
| Sahneleri senkronlar | Sunucu sahne değiştirince client'ları da götürür | `SceneManager` (2.3) |
| Zamanı sayar | Ağ "tick"ini sayar, sunucu ve client zamanını tutar | `NetworkTickSystem`, `ServerTime`, `LocalTime` (3.2) |
| Mesajları taşır | NetworkVariable ve RPC mesajlarını paketleyip Transport'a verir | (1.5, 1.6) |

Kısaca: **NetworkManager "ne gönderileceğine" karar verir, Transport "nasıl gönderileceğine".**

### Inspector'daki parametreler
**Temel ayarlar** (her projede bakılır):

| Parametre | Ne işe yarar | Bizim projede |
|---|---|---|
| **Network Transport** | Mesajları taşıyan "postacı" component. Boş kalırsa hiçbir şey çalışmaz. | `UnityTransport` |
| **Player Prefab** | Her bağlanan client için otomatik doğacak oyuncu. Boş bırakırsan kimse otomatik doğmaz. Prefab'da NetworkObject olmalı. | 1.1'de boş, 1.4'ten sonra dolu |
| **Network Prefabs Lists** | Ağda spawn edilebilecek **tüm** prefab'ların listesi. Listede olmayan prefab spawn edilemez. | `DefaultNetworkPrefabs.asset` |
| **Tick Rate** | Saniyede kaç kez ağ güncellemesi gönderilir. Yüksek: daha akıcı ama daha çok trafik. | 30 (3.2b'de 10) |
| **Connection Approval** | Açıksa sunucu her yeni client'ı kabul/ret eder. | 2.1'de açık |
| **Enable Scene Management** | Açıksa sunucu sahne değiştirince client'lar da otomatik geçer. | Açık |
| **Run In Background** | Pencere odakta değilken de oyun çalışmaya devam eder. Multiplayer testte **mutlaka açık** olmalı, yoksa arkadaki pencere donar. | Açık |
| **Log Level** | Console'a ne kadar NGO logu yazılsın (Developer / Normal / Error / Nothing). | Normal |

**İleri ayarlar** (çoğu zaman varsayılan kalır):

| Parametre                                                     | Ne işe yarar                                                                                                                            |
| ------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------- |
| **Protocol Version**                                          | Oyunun ağ sürüm numarası. Sunucu ve client farklıysa bağlanamaz. Eski sürüm client'ları dışarıda tutmak için artırılır.                 |
| **Force Same Prefabs**                                        | Client'ın prefab listesi sunucununkiyle aynı değilse bağlantıyı reddeder. (1.4 notlarındaki "disconnected by server" sorununun sebebi.) |
| **Client Connection Buffer Timeout**                          | Bağlanan client'ın onaylanması için tanınan süre (sn). Dolarsa atılır.                                                                  |
| **Connection Data**                                           | Connection Approval açıkken client'ın sunucuya gönderdiği veri (örn. şifre, isim). Genelde koddan ayarlanır.                            |
| **Load Scene Time Out**                                       | Sahne yüklemesi için en fazla beklenen süre (sn).                                                                                       |
| **Spawn Timeout**                                             | Client bir nesnenin mesajını alıp nesneyi henüz bulamazsa ne kadar bekleyeceği (sn).                                                    |
| **Recycle Network Ids** / **Network Id Recycle Delay**        | Silinen nesnelerin id'leri bir süre (sn) sonra yeniden kullanılsın mı.                                                                  |
| **Enable Time Resync** / **Time Resync Interval**             | Client saatini belirli aralıklarla sunucu saatiyle yeniden eşitler.                                                                     |
| **Ensure Network Variable Length Safety**                     | NetworkVariable okumada boyut kontrolü yapar. Hata ayıklamaya yarar, biraz trafik ekler.                                                |
| **Rpc Hash Size**                                             | RPC isimlerinin 32 mi 64 bit mi hash'leneceği. Çakışma yoksa dokunma.                                                                   |
| **Network Topology**                                          | `Client Server` (bizim kullandığımız) ya da `Distributed Authority` (yetkinin client'lara dağıtıldığı yeni mod).                        |
| **Use CMB Service**, **Auto Spawn Player Prefab Client Side** | Sadece Distributed Authority modu için.                                                                                                 |
| **Enable Network Logs**                                       | Client'larda oluşan NGO hatalarını sunucuya da gönderir.                                                                                |
| **Network Profiling Metrics**                                 | Multiplayer Tools profiler'ı için ölçüm toplar.                                                                                         |

### UnityTransport (postacı) parametreleri
NetworkManager'ın hemen altındaki component. Asıl "IP, port, bekleme süreleri" burada:

| Parametre | Ne işe yarar | Değer |
|---|---|---|
| **Connection Data → Address / Port** | Client'ın bağlanacağı adres. | `127.0.0.1 : 7777` |
| **Server Listen Address** | Sunucunun dinlediği adres. Boşsa uygun olanı seçer. LAN / dedicated server için `0.0.0.0`. | boş |
| **Connect Timeout MS** × **Max Connect Attempts** | Client'ın bağlanmak için kaç kez, ne aralıkla deneyeceği. | 1000 ms × 60 ≈ 60 sn |
| **Disconnect Timeout MS** | Karşı taraftan bu kadar süre ses gelmezse "koptu" sayılır. | 30000 ms |
| **Heartbeat Timeout MS** | Trafik yoksa "hâlâ buradayım" sinyali ne sıklıkla gönderilir. | 500 ms |
| **Max Packet Queue Size** / **Max Payload Size** | Bir karede kuyruğa girebilecek paket sayısı / en büyük mesaj boyutu. | 128 / 6144 |
| **Protocol Type** | `Unity Transport` (doğrudan IP) ya da `Relay Unity Transport` (4.1'deki Relay). | Unity Transport |
| **Use Web Sockets** / **Use Encryption** | WebGL için WebSocket, şifreli bağlantı. | kapalı |

### Akılda kalacak kurallar
- Sahnede **tek** NetworkManager olur. Sahne değişince de yok olmaz (`DontDestroyOnLoad`).
- Ayarlar `Start...()` çağrılmadan **önce** yapılır. Oturum başladıktan sonra değiştirmenin çoğu zaman etkisi olmaz.
- Sunucu ve client'ın ayarları (Protocol Version, prefab listesi, Tick Rate) **aynı** olmalı.
- `ConnectedClientsIds` gibi bağlantı listeleri **sadece sunucuda** doludur.
