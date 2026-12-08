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
