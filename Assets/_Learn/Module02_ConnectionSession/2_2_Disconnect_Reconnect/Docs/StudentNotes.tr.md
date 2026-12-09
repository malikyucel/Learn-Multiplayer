# 2.2 – Bağlantı Kopması: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "Kır'da tam olarak ne yapmaya çalışıyoruz? Yapamadım. Client host olmasa bile tekrar tekrar bağlanmaya çalıştı."

### Kır'ın amacı tek cümleyle
Kopmadan sonra yeniden bağlanırken **NGO'nun eski bağlantıyı kapatmasını beklemezsen** ne olduğunu görmek.

| | Doğru kod ([R] kapalı) | Kır ([R] açık) |
|---|---|---|
| Kopma haberi gelince | Bekle: `IsListening` ve `ShutdownInProgress` false olsun | **Hemen** `StartClient()` |
| NGO ne diyor? | Başlatmayı kabul eder | "Zaten açık bir bağlantım var" → `Can't start while listening`, `False` döner |
| Sonuç | Host geri açılınca client geri gelir | Client tek hakkını "meşgul" sesine harcar, **bir daha denemez** |

Benzetme: telefonu kapattın, hat daha boşalmadan hemen tekrar aradın, "meşgul" sesi geldi ve bir daha aramadın.

Neden hat dolu? NGO kopma haberini verirken (`ClientDisconnected`) eski bağlantıyı **henüz kapatmamıştır**. Sıra şöyle:
```
1. Bağlantı koptu
2. NGO bizim callback'imizi çağırır   ← Kır burada StartClient() diyor: IsListening hâlâ true → RED
3. NGO kendini kapatır (Shutdown)    ← IsListening ancak burada false olur
```

### Senin denemende neden olmadı? (Benim hatam)
İlk yazdığım kod, kopma sebebine bakıp şöyle karar veriyordu: "Sunucu bir sebep yazdıysa bilerek atılmışımdır, tekrar deneme."

Ama NGO'nun kaynağına bakınca gördüm: **host kapanırken NGO client'lara kendisi bir sebep yolluyor**: `Disconnected due to host shutting down.` Yani host'u kapattığında client "bilerek atıldım" sanıp **hiç denemiyordu**. Kır satırına da hiç ulaşılmıyordu. Sen bu yüzden Kır'ı göremedin.

Düzeltme: artık sadece **bizim** sunucunun bilerek gönderdiği üç sebep "dönme" anlamına geliyor:
```csharp
const string KickReason = "Host seni attı.";
const string BanReason = "Yasaklandın.";
const string BannedReason = "Yasaklısın.";
```
Host kapanması bunlardan biri değil, o yüzden client tekrar dener (Deney 4). [R] açıksa Kır çalışır.

Ders: "sebep var mı?" yerine **"hangi sebep?"** diye bak. Gerçek oyunlarda bunun için metin yerine bir **sebep kodu** gönderilir (ör. 1 = atıldın, 2 = yasaklandın).

### "Host olmasa bile tekrar tekrar bağlanmaya çalışıyordu"
Bu, [R] **kapalıyken** beklenen davranış: sunucu yokken `Client`'a basınca bağlanamaz (`MaxConnectionAttempts`), bu bilerek atılmak değil, o yüzden 5 kez dener:
```
Deneme 1/5: 2 sn bekle → ~5 sn bağlanmaya çalış → olmadı
Deneme 2/5: 2 sn bekle → ~5 sn ... 
...
5 deneme bitti → VAZGEÇTİM
```
Toplam ~35 sn sürer, o yüzden "sonsuza kadar deniyor" gibi görünür. Bu sürede host'u açarsan client içeri girer.

### "Client her denemede bağlandı" sanmak
ConnectionPanel'de `Role: Client` yazması **bağlandın demek değil**. `StartClient()` çağrılınca rol hemen "Client" olur ama kapıyı hâlâ çalıyorsundur. Altında `Connecting... 3.0s` sayacı varsa **içeride değilsin**. Bağlandığını şuralardan anla:
- 2.2 panelinde `Bağlandım. Yeni id'm: ...`
- Sahnede kendi küpün görünür
