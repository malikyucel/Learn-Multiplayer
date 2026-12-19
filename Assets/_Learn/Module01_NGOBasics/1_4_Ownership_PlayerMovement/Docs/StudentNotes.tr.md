# 1.4 – Sahiplik ve Hareket: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "Ignore Ownership'i açtım ama yine sadece kendi küpüm hareket etti. Neden?"
Çünkü NetworkTransform'un Authority Mode'u **Owner**. Sahibi olmadığın küpte NetworkTransform **her karede** pozisyonu sahibinden gelen değerle ezer. Bu, bizim `Update`'imizden sonra ve ekran çizilmeden önce olur. Script küpü gerçekten oynatıyor, ama sen bunu bir kare bile göremiyorsun.

- **IsOwner kontrolü:** "Klavyeyi kim dinlesin?"
- **NetworkTransform (Owner):** "Pozisyonu kim yazabilir?"
- İkisi birden kapanınca ([I] + [N]) ekranlar birbirinden kopar.

## "Prefab'ı değiştirdikten sonra client bağlanmıyor"
Console'daki `disconnected by server` mesajı, sunucunun client'ı reddettiği anlamına gelir. Multiplayer Play Mode'daki virtual player **ayrı bir Unity kopyası**. Prefab'ı değiştirince editör yeni hâli bilir, ama virtual player eski hâlde kalabilir. İki taraf farklı ayarla çalışınca sunucu "sen benden değilsin" der.

**Çözüm:** Play'i durdur, Multiplayer Play Mode penceresinde virtual player'ı kapatıp aç.

**Gerçek hayattaki karşılığı:** Sunucu ve client'ın aynı sürümü çalıştırması gerekir.

Ayrıca Play sırasında Inspector'da yaptığın değişiklik **sadece editör penceresini** etkiler. Bu yüzden kır adımları tuşa bağlandı.

## "NetworkTransform'da rotate ve scale yapmıyoruz ama Sync açık. Gereksiz değer gitmiyor mu?"
Sanıldığı kadar gereksiz değil, çünkü NetworkTransform **sadece değişen eksenleri** gönderir. Her tick'te her ekseni bir önceki gönderilen değerle karşılaştırır. Fark **Threshold**'dan küçükse o ekseni hiç yazmaz. Küp hiç dönmüyor, hiç büyümüyor. Bu yüzden normal oyun sırasında rotation ve scale için **0 byte** gider. Y ekseni de sabit (0.5), o da gitmez. Pratikte sadece Position X ve Z gidiyor.

Peki kapatmak ne kazandırır?
- **Tam senkron anlarında** (spawn, yeni oyuncu katılması, teleport) açık olan **bütün** eksenler bir kez gönderilir. Kapatırsan bu birkaç byte da gitmez.
- Her tick'teki karşılaştırma sayısı azalır (çok az CPU).
- Asıl önemlisi **niyet** belli olur: "Bu nesne dönmez" demiş olursun. Biri yanlışlıkla döndürürse o dönüş ağa gitmez, sadece kendi ekranında kalır.

**Kural:** Az nesne varsa fark yok, varsayılan kalabilir. Yüzlerce nesne varsa (mermiler, NPC'ler) kullanılmayan eksenleri kapat.

### NetworkTransform'un önemli ayarları
| Ayar | Bizde | Ne işe yarar |
|---|---|---|
| **Authority Mode** | Owner | Pozisyonu kim yazar: **Server** (3.1'deki sunucu yetkili hareket) ya da **Owner** (sahibi yazar, hileye açık ama gecikme hissi yok). |
| **Sync Position / Rotation / Scale X-Y-Z** | Hepsi açık | Hangi eksenlerin senkronlanacağı. Kapalı eksen hiç gönderilmez. |
| **Position / Rot Angle / Scale Threshold** | 0.001 / 0.01 / 0.01 | Bu değerden küçük değişiklikler gönderilmez. Büyütürsen trafik azalır, hareket biraz daha "basamaklı" olur. |
| **Interpolate** | Açık | Uzaktaki kopyada değerler arası yumuşak geçiş yapar. Kapatırsan hareket tick hızında (saniyede 30 kez) zıplar. Bedeli biraz gecikme (3.2b'de detaylı). |
| **In Local Space** | Kapalı | Dünya yerine parent'a göre pozisyon gönderir. Parent'lı nesnelerde açılır. |
| **Use Half Float Precision** | Kapalı | Sayıları yarım hassasiyetle gönderir, trafik yaklaşık yarıya iner. |
| **Use Quaternion Synchronization / Compression** | Kapalı | Açılara takılma (gimbal lock) sorunu olan, her yöne dönen nesnelerde. |
| **Use Unreliable Deltas** | Kapalı | Ara güncellemeleri hızlı ama kaybolabilir kanaldan gönderir. |

Teleport (anında yer değiştirme) için pozisyonu doğrudan değiştirme, `networkTransform.Teleport(...)` kullan. Yoksa interpolation nesneyi oraya kaydırarak götürür.
