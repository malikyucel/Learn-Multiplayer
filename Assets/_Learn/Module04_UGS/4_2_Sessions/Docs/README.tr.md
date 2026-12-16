# 4.2 – Lobby / Sessions: Oda Kurmak ve Katılmak

> **Modül 4 – İnternet Üzerinden Oynamak (Unity Gaming Services)** · Sahne: `Scenes/4_2_Sessions.unity` · Script: `Scripts/SessionPanel.cs` · Oyuncu prefab'ı: 2.5'teki `ScorePlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
4.1'de Relay'i elle kurduk: yer ayırt, kod al, transport'a ver, `StartHost`. Arkadaşına da kodu WhatsApp'tan yazman gerekiyordu.

Gerçek oyunlarda genelde bir **oda listesi** olur: odalar görünür, birine tıklarsın, girersin. Odada kimlerin olduğu, oda dolu mu, gibi bilgiler de görünür. Bunu Unity'nin **Lobby** servisi yapar. **Sessions API** ise Lobby ile Relay'i ve NGO'yu birleştirir:

- `CreateSessionAsync(... .WithRelayNetwork())` → lobide oda kaydı + Relay yer ayırtma + **`StartHost` kendiliğinden**.
- `JoinSessionByIdAsync` / `JoinSessionByCodeAsync` → odaya kayıt + Relay'e katılma + **`StartClient` kendiliğinden**.
- `LeaveAsync` → odadan çık + **NGO'yu kapat**.

4.1'deki bütün adımlar tek satıra indi.

## Başlamadan önce
- [4.1 – Relay](../../4_1_Relay/Docs/README.tr.md): giriş, profil, allocation, join code. Burada hepsi perde arkasında oluyor.
- Paket aynı: `com.unity.services.multiplayer`. Lobby de Relay gibi bulut projesinde açık olmalı (4.1 çalıştıysa büyük ihtimalle açık; değilse cloud.unity.com → proje → **Lobby** → etkinleştir).

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Session (oda)** | Lobby servisindeki bir kayıt: adı, en fazla kaç kişi, içindeki oyuncular, kodu. |
| **İki katman** | **Lobi** = odanın ilan panosu (kim var, oda dolu mu). HTTP ile, birkaç saniyede bir güncellenir. **NGO** = oyunun kendisi (hareket, RPC). Relay üzerinden, anlık. İkisi ayrı şeyler. |
| **`SessionOptions`** | Odayı kurarken: `Name`, `MaxPlayers`, `IsPrivate`, `Password`, oyuncu ve oda özellikleri. |
| **`.WithRelayNetwork()`** | "Bu odanın oyununu Relay üzerinden kur, NGO'yu da sen başlat." |
| **`QuerySessionsAsync`** | Açık (gizli olmayan) odaların listesini getirir. |
| **Gizli oda (`IsPrivate`)** | Listede görünmez, sadece **kodla** girilir. Arkadaşlarla özel oyun için. |
| **Player property** | Oyuncuya iliştirilmiş küçük bilgi (burada adı). `Member`: sadece odadakiler görür. `Public`: odanın dışından da görülür. |
| **Host** | Odayı kuran. Host `LeaveAsync` yaparsa oda silinir, herkes düşer. |

### Akış
```
A (kurar)                                 LOBBY + RELAY (Unity)                     B (katılır)
CreateSessionAsync(Name, 4, .WithRelayNetwork())
   ├─ lobide oda kaydı ─────────────────►  "Ali odası" 1/4
   ├─ Relay yer ayırtma
   └─ StartHost (kendiliğinden)
                                                     ◄───────── QuerySessionsAsync  (listeyi getir)
                                           "Ali odası" 1/4 ───►  listede görünür
                                                     ◄───────── JoinSessionByIdAsync(id)
                                           "Ali odası" 2/4          ├─ Relay'e katılma
                                                                    └─ StartClient (kendiliğinden)
          ◄═══════════ NGO oyunu Relay üzerinden ═══════════►
```

## Nasıl çalıştırılır
1. `Scenes/4_2_Sessions.unity` sahnesini aç, Play. İki pencerede de "Giriş yapıldı" yazısını bekle.
2. **Editörde**: istersen adını ve oda adını değiştir, **Oda kur**. Panelde oda adı, kod ve **LOBİ – oyuncular** listesi çıkar (sadece sen, [HOST]). **NGO – rol: Host**.
3. **Virtual player'da**: **Listeyi yenile**. Oda listede `1/4` olarak görünür. **Katıl**.
4. İki pencerede de LOBİ listesinde iki isim görünür. Editörde NGO satırı `bağlı: 2`. WASD ile yürü.
5. Virtual player'da **Odadan çık (LeaveAsync)**. Editörde lobi listesi tek kişiye düşer, NGO bağlantısı da kopar (Console: `Lobi: oyuncu ayrıldı`, `NGO: bağlantı koptu`).

### Deney 1: Lobi ile NGO ayrı katmanlar
- Biri katılınca Console'da iki ayrı satır görürsün: `Lobi: oyuncu katıldı ...` ve `NGO: bağlandı id=...`. Genelde farklı anlarda gelirler. Biri ilan panosu, biri oyun.
- Lobi listesindeki isimler NGO'dan değil, Lobby servisinden geliyor. Oyun bağlantısı hiç kurulmasa bile odadakileri görebilirsin. Oyun başlamadan önceki "bekleme odası" ekranları bu yüzden mümkün.

### Deney 2: Gizli oda
1. Odadan çık. **Gizli oda** kutusunu işaretle, **Oda kur**. Panelde `(gizli)` yazar.
2. Virtual player'da **Listeyi yenile**: oda **görünmez**.
3. Editörde **Kodu kopyala**, virtual player'da **Paste** → **Kodla katıl**. Girer.

### Deney 3: Host ayrılırsa
- İki kişi odadayken **editörde (host)** **Odadan çık**. Oda silinir. Virtual player'da Console: `Lobi: odadan çıkarıldın (ya da oda silindi)` ve NGO bağlantısı kopar. Panel yeniden oda listesine döner.
- Host'suz oyun devam edemez çünkü NGO sunucusu host'un bilgisayarındaydı. (Sessions API'nin "host migration" özelliği var ama bu dersin konusu değil.)

## Kır: Odadan LeaveAsync yerine NetworkManager.Shutdown ile çık
1. Editörde oda kur, virtual player katılsın.
2. **Virtual player'da** **"KIR: sadece NetworkManager.Shutdown"**.
3. Virtual player'da panel hâlâ odada gibi görünür, ama **NGO – rol: KAPALI**. Console'da SDK uyarır: `Do not call NetworkManager.Shutdown when using a session. Use ISession.LeaveAsync instead.`
4. **Editörde**: NGO `bağlı: 1` oldu (oyun bağlantısı koptu, küp kayboldu). Ama **LOBİ listesinde iki kişi** duruyor. Lobby'ye kimse "çıktım" demedi.
5. Bir üçüncü pencere (ya da sen çıkıp tekrar listeye baksan) odayı `2/4` görür: içinde **hayalet oyuncu** var. Oda 4 kişilik olsa ve 3 kişi böyle çıksa oda "dolu" görünür ama içinde tek kişi oynar.
6. Ders: Sessions kullanıyorsan çıkış her zaman **`LeaveAsync`**. O, hem lobiden siler hem NGO'yu kapatır. Düzeltmek için virtual player'da **Odadan çık (LeaveAsync)**.

## Kod turu
**`SessionPanel.cs`** (4.1'deki RelayPanel'in yerine, NetworkManager nesnesinde)
- `Start`: 4.1'deki gibi profil + `InitializeAsync` + anonim giriş, sonra oda listesini getir.
- `CreateRoom`: `new SessionOptions { Name, MaxPlayers, IsPrivate, PlayerProperties }.WithRelayNetwork()` → `CreateSessionAsync`. `StartHost` kodda **yok**, SDK çağırıyor.
- `RefreshRooms`: `QuerySessionsAsync` → `ISessionInfo` listesi (ad, `MaxPlayers`, `AvailableSlots`).
- `JoinById` / `JoinByCode`: `JoinSessionByIdAsync` / `JoinSessionByCodeAsync`. `StartClient` yine SDK'da.
- `Use`: `ISession` olaylarına abone olur: `PlayerJoined`, `PlayerHasLeft`, `RemovedFromSession`, `Deleted`.
- `Leave`: `session.LeaveAsync()`. `WrongLeave`: Kır adımı.
- `DrawRoom`: oyuncu listesi `session.Players`'tan; ad, oyuncu özelliği `"name"`'den okunuyor.

## Tuzaklar
- Sessions ile `NetworkManager.StartHost/StartClient/Shutdown`'ı **elle çağırmak**: SDK zaten çağırıyor. Elle çağırınca lobi ile oyun birbirinden kopar (Kır).
- Oda listesi **kendiliğinden yenilenmez**. `QuerySessionsAsync` o anın fotoğrafıdır. Burada "Listeyi yenile" butonu var. Çok sık sorgulamak servisin istek sınırına takılır (birkaç saniyede bir yeter).
- Lobi güncellemeleri anlık değil, NGO'dan birkaç saniye geride kalabilir. Oyun mantığını (skor, hareket) lobiye değil, NGO'ya koy.
- Oyuncu adını `Public` yapmazsan odanın dışından görünmez. Hassas bilgi koyma: lobi bilgileri herkes tarafından okunabilir olabilir.
- Host oyunu kapatırsa oda silinir. Kalıcı oda istiyorsan dedicated server gerekir (4.3).
- Multiplayer Play Mode'da profil vermemek: iki pencere aynı oyuncu olur, "zaten bu odadasın" hatası alırsın.

## Önceki / Sonraki
[← 4.1 – Relay](../../4_1_Relay/Docs/README.tr.md) · Sonraki: [4.3 – Dedicated server build →](../../4_3_Dedicated_Server/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
