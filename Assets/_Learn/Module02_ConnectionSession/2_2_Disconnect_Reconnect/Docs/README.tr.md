# 2.2 – Bağlantı Kopması ve Yeniden Bağlanma

> **Modül 2 – Bağlantı ve Oturum** · Sahne: `Scenes/2_2_Disconnect_Reconnect.unity` · Scriptler: `Scripts/DisconnectLab.cs`, `Scripts/DisconnectPlayer.cs` · Prefab: `Prefabs/DisconnectPlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Oyuncular oyundan hep düzgünce çıkmaz. Bazen kendisi çıkar, bazen sunucu onu atar, bazen de bağlantı kendiliğinden kopar (host kapandı, internet gitti). Bu derste üç şey öğreneceksin:
1. Bir bağlantının **neden** koptuğunu anlamak.
2. Sunucu olarak birini **atmak** ve **yasaklamak**.
3. Client olarak, kopma kendiliğinden olduysa **otomatik yeniden bağlanmak**. Ama sadece o zaman.

## Başlamadan önce
- [2.1 – Connection Approval](../../2_1_Connection_Approval/Docs/README.tr.md): `ConnectionData`, `ApprovalCheck`, `response.Reason`.
- [2.1 öğrenci notları](../../2_1_Connection_Approval/Docs/StudentNotes.tr.md): "neden tekrar girince id değişiyor?" sorusu. Bu ders o sorunun devamı.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **OnConnectionEvent** | Bağlanma/kopma olaylarının hepsini tek yerden veren olay. `OnClientConnectedCallback` ve `OnClientDisconnectCallback`'in yenisi. |
| **ConnectionEvent.ClientConnected / ClientDisconnected** | Olayın türü. `data.ClientId` kimin bağlandığını/koptuğunu söyler. |
| **DisconnectReason** | Neden koptu? Sunucu bir sebep yazdıysa o (`DisconnectClient(id, sebep)`, host kapanınca NGO'nun kendi yazdığı `Disconnected due to host shutting down.`), yoksa NGO'nun teknik mesajı (`[Disconnect Event]...`). **Callback içinde hemen oku**, sonra silinebilir. |
| **DisconnectClient(id, sebep)** | Sunucu birini atar. Sebep client'a gider. |
| **Transport DisconnectEvent** | Taşıyıcı (UnityTransport) katmanında ne oldu? Aşağıdaki tablo. |
| **Kalıcı anahtar** | Client id her girişte değişir. Oyuncuyu tanımak için değişmeyen bir şey lazım. Bu derste `ConnectionData` ile gönderilen 4 harflik anahtar. |

### Kopma türleri (`NetworkTransport.DisconnectEvents`)
| Olay | Ne oldu? | Ne zaman fark edilir? |
|---|---|---|
| `TransportShutdown` | **Ben** kapattım (Shutdown). | Hemen |
| `ClosedByRemote` | **Karşı taraf** düzgünce kapattı (host kapandı, sunucu attı). | Hemen |
| `ProtocolTimeout` | Karşı taraftan uzun süre **hiç ses gelmedi** (çöktü, internet gitti). | **Disconnect Timeout** dolunca (bu sahnede 30 sn) |
| `MaxConnectionAttempts` | Bağlanmaya çalıştım, **ulaşamadım**. | **Max Connect Attempts × Connect Timeout** dolunca (bu sahnede 5 × 1 sn) |

Bu ayarların hepsi NetworkManager objesindeki **UnityTransport** bileşeninde.

### Client'ın kararı: tekrar denemeli miyim?
```
Bağlantım koptu
 ├─ Kendim mi çıktım?                  → DENEME  (bilerek çıktım)
 ├─ Sunucu beni BİLEREK mi gönderdi?   → DENEME  (sebep "Host seni attı." / "Yasaklandın." / "Yasaklısın.")
 └─ Hayır (host kapandı, ulaşamadım)   → BEKLE → TEKRAR DENE (en fazla 5 kez)
```
"Bilerek mi?" sorusunu sebebe bakarak cevaplıyoruz. Sunucu ve client aynı script'i çalıştırdığı için bu üç sebep metnini ikisi de biliyor (`KickReason`, `BanReason`, `BannedReason`). Gerçek oyunlarda metin yerine bir sebep **kodu** gönderilir.

Neden her zaman denemiyoruz? Atılan biri hemen geri gelirse "atmak" bir işe yaramaz. Yasaklı biri durmadan denerse sunucuyu boşuna meşgul eder.

## Nasıl çalıştırılır
1. Sahneyi aç, Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. Sağ üstte "2.2" paneli var. İki pencerede de **anahtarını** göreceksin (örn. `AB12`). Her pencerenin anahtarı farklı ve Play süresince değişmiyor.
3. Host panelinde bağlı client'ların listesi ve her birinin yanında **At** / **Yasakla** butonları var.

### Deney 1: Kendin çık
Client'ta **Shutdown**'a bas.
- Host paneli: `AYRILDI: client 1 ... | olay: ClosedByRemote`
- Client paneli: `Kendim çıktım → tekrar DENEMİYORUM.`

### Deney 2: Atılmak
Client'a tekrar bağlan. Host panelinde client'ın yanındaki **At**'a bas.
- Client paneli: `sebep: Host seni attı.` ve `Bilerek gönderildim ('Host seni attı.') → tekrar DENEMİYORUM.`
- Client'ın küpü host'ta yok olur.

### Deney 3: Tekrar hoş geldin
Atıldıktan sonra client'ta elle **Client**'a bas.
- Host paneli: `client 3 = anahtar AB12 (3. giriş, TEKRAR HOŞ GELDİN)` (sayılar sende farklı olabilir)
- Küpün **rengi ve id etiketi değişti**, çünkü NGO seni yeni biri sanıyor. Ama **anahtar aynı**, sunucu seni tanıdı.

Ders: oyuncuyu **id ile değil, kalıcı bir anahtarla** tanı. Gerçek oyunda bu, giriş servisinin verdiği Player ID'dir.

### Deney 4: Kendiliğinden kopma ve otomatik yeniden bağlanma
Client bağlıyken **host'ta Shutdown**'a bas. Client paneline bak:
1. `Bağlantım koptu | olay: ClosedByRemote | sebep: Disconnected due to host shutting down.` (NGO kapanırken client'lara bunu kendisi yollar. Bilerek atılmak değil, o yüzden deniyoruz.)
2. `Yeniden deneme 1/5: 2.0 sn sonra` geri sayım
3. `Deneme 1/5: StartClient() → True`, sonra ~5 sn içinde host'a ulaşamaz: `olay: MaxConnectionAttempts`
4. `Deneme 2/5...`

Şimdi denemeler sürerken **host'ta tekrar Host**'a bas. Bir sonraki denemede client kendiliğinden girer: `Bağlandım. Yeni id'm: ...`. Host da anahtarı hatırlar: `TEKRAR HOŞ GELDİN`.

Host'u hiç açmazsan 5 denemeden sonra: `5 deneme bitti → VAZGEÇTİM.`

### Deney 5: Yasakla
Host panelinde **Yasakla**'ya bas. Client'ta elle **Client**'a bas.
- Client: `sebep: Yasaklısın.` → tekrar denemez. (2.1'deki approval reddi.)
- Host paneli: `Yasaklılar: AB12`. **Temizle**'ye basınca tekrar girebilir.

Fark: **At** = "şimdilik çık", hemen geri gelebilir. **Yasakla** = kapıdaki görevli (approval) bu anahtarı bir daha içeri almaz.

## Kır
**Ne deniyoruz?** Doğru kod (`Reconnect`) kopmadan sonra önce NGO'nun eski bağlantıyı **kapatmasını bekliyor**, sonra yeniden bağlanıyor. Kır'da bu beklemeyi siliyoruz: kopma haberi gelir gelmez, aynı anda `StartClient()` çağırıyoruz. Telefonu kapatıp hat boşalmadan hemen tekrar aramak gibi: "meşgul" sesi gelir.

**Adımlar** (iki pencere de Play'de, client bağlı):
1. **Client penceresine** tıkla, **[R]**'ye bas. Panelde `beklemeden yeniden bağlan: AÇIK` yazmalı.
2. **Host penceresinde** ConnectionPanel'deki **Shutdown**'a bas.
3. Client paneline bak:
   - `Bağlantım koptu | ... | sebep: Disconnected due to host shutting down.`
   - `KIR: beklemeden StartClient() → False  (IsListening=True)`
   - `StartClient() reddedildi! Console'daki uyarıya bak.`
4. Client'ın Console'unda NGO'nun uyarısı: `Can't start while listening`.
5. Host'ta tekrar **Host**'a bas. Client **geri gelmez**: tek denemesini "meşgul" sesine harcadı ve bir daha denemedi. [R] kapalıyken (Deney 4) ise geri geliyordu.

**Neden reddedildi?** `ClientDisconnected` olayı geldiğinde NGO eski bağlantıyı **henüz kapatmamıştır**. Önce bizim callback'imizi çağırır, kapanmayı **sonra** yapar. O anda `IsListening` hâlâ `true`, NGO "zaten bir bağlantım açık" deyip yeni başlatmayı reddeder. Doğru yol, `Reconnect`'te olduğu gibi `IsListening` ve `ShutdownInProgress` false olana kadar beklemek.

Bitirince **[R]**'ye tekrar bas (kapalı), client'ta elle **Client**'a bas.

> **Dikkat:** ConnectionPanel'de `Role: Client` yazması **bağlandın demek değildir**. Altında `Connecting... 3.0s` gibi bir sayaç varsa hâlâ kapıyı çalıyorsun. Bağlandığını 2.2 panelindeki `Bağlandım. Yeni id'm: ...` satırından anla.

## Kod turu
**`DisconnectLab.cs`** (NetworkManager objesinde, düz MonoBehaviour)
- `Awake`: 4 harflik anahtarı üretir. `Start`: anahtarı `ConnectionData`'ya koyar, `ApprovalCheck` ve `OnConnectionEvent`'e abone olur.
- `ApprovalCheck` (sunucu): yasaklı anahtarı reddeder. Anahtar başına giriş sayısını tutar, id → anahtar eşleşmesini kaydeder.
- `OnConnectionEvent` (herkes): `ClientConnected` / `ClientDisconnected`. Kopmada `DisconnectReason` ve transport olayını **hemen** okur. Client'taysa `DecideReconnect`'i çağırır.
- `DecideReconnect` (client): yukarıdaki karar ağacı. Kendim çıktım / sunucu sebep söyledi → dur. Yoksa `Reconnect`.
- `Reconnect` (client, coroutine): NGO'nun kapanmasını bekler, `retryDelay` kadar bekler, `StartClient()`. Başarısızsa yine `ClientDisconnected` gelir ve döngü devam eder.
- `KickedOnPurpose`: sebep, sunucunun bilerek gönderdiği üç metinden biri mi? (`KickReason`, `BanReason`, `BannedReason`)
- `Kick` / `Ban` (sunucu): `DisconnectClient(id, sebep)`. Ban ayrıca anahtarı `banned` kümesine ekler.

**`DisconnectPlayer.cs`**: renk + WASD + başının üstünde `id N` etiketi.

**Sahne:** 2.1'in kopyası. NetworkManager: **Connection Approval açık**, Player Prefab = DisconnectPlayer, UnityTransport'ta **Max Connect Attempts = 5** (varsayılan 60, yani bir deneme 60 sn sürerdi).

## Tuzaklar
- `DisconnectReason`'ı callback'ten sonra okumak: boş ya da başka bir şey olabilir. Callback içinde bir değişkene kopyala.
- Kopma callback'i içinde hemen `StartClient()` çağırmak (Kır).
- Her kopmada körü körüne yeniden denemek: atılan/yasaklanan oyuncu durmadan geri gelir.
- "Sunucu bir sebep yazdıysa bilerek atılmışımdır" demek: host kapanınca da NGO bir sebep yazar (`Disconnected due to host shutting down.`). Bilerek atılmayı ayırt etmek için kendi sebeplerini (ya da sebep kodlarını) tanı.
- Sonsuza kadar denemek: bir sınır koy (`maxRetries`) ve denemeler arasında bekle.
- Oyuncuyu client id ile tanımak: yeniden bağlanınca id değişir. Kalıcı bir anahtar kullan.
- Çöken ya da interneti giden bir oyuncu hemen fark edilmez: sunucu **Disconnect Timeout** kadar (varsayılan 30 sn) bekler. Bu sürede oyuncu sahnede "donmuş" durur.
- Sunucudaki `joinCount` ve `banned` sadece bellekte. Host kapanıp açılınca (Play süresince) kalır, ama Play'i durdurunca silinir. Gerçek oyunda bir veritabanında tutulur.

## Önceki / Sonraki
[← 2.1 – Connection Approval](../../2_1_Connection_Approval/Docs/README.tr.md) · Sonraki: [2.3 – Ağ üzerinden sahne yönetimi →](../../2_3_Network_Scenes/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
