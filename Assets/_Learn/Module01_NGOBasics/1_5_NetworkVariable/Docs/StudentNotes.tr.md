# 1.5 – NetworkVariable: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## Sahiplik ile yazma izni aynı şey değil
Client'ın küpünün sahibi client'ın kendisi, ama küpün rengini (`colorIndex`) yine de değiştiremiyor. Sebebi, hangi değişkeni kimin yazabileceğini **değişkenin kendisinin** belirlemesi:
- `score`: Yazma izni Owner, yani sahibi yazar.
- `colorIndex`: Yazma izni Server (varsayılan), yani sahip olsan bile yazamazsın.

Client sunucunun değişkenini değiştirmek istiyorsa sunucudan **istemesi** gerekir. Bunun yolu RPC (ders 1.6).

## "Client'ı kapatıp açınca `score` kaldığı yerden devam etti, `localScore` sıfırlandı"
Doğru yorum: **Host kapanmadığı için değer kaybolmadı.** NetworkVariable'ın asıl değeri sunucuda yaşar, client'taki sadece bir kopya.
- Client ayrılınca kendi makinesindeki küp kopyaları silinir. `localScore` da onlarla birlikte gider.
- Tekrar bağlanınca küpler yeniden oluşur ve sunucu güncel NetworkVariable değerlerini gönderir.
- `localScore` ağdan habersiz olduğu için 0'dan başlar.

**Ek:** Bu, **host'un küpü** için geçerli. Client'ın **kendi küpü** de sıfırlanır, çünkü client ayrılınca NGO onun player nesnesini sunucuda da siler ve tekrar bağlanınca yepyeni bir oyuncu oluşturur. Değer sunucuda yaşar, ama **nesne yaşadığı sürece**.

## Kır [K]: renk gri ama sayı doğru
- **Değer geldi:** Etiket `.Value`'dan okuduğu için doğru gösteriyor.
- **Ama kimse uygulamadı:** Rengi değiştiren kod sadece `OnValueChanged` içinde, ve bu olay **ilk gelen değer için çalışmaz**.
- **Host C'ye basınca düzeldi:** Gerçek bir değişiklik oldu ve `OnValueChanged` çalıştı.

**Kural:** `OnNetworkSpawn`'da hem olaya abone ol, hem de şu anki değeri bir kez kendin uygula.
