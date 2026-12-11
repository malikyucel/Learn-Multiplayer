# 2.4 – Oyuncu Adı: FixedString ve INetworkSerializable

> **Modül 2 – Bağlantı ve Oturum** · Sahne: `Scenes/2_4_Player_Names.unity` · Scriptler: `Scripts/PlayerCard.cs`, `Scripts/NamePlayer.cs` · Prefab: `Prefabs/NamePlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Şimdiye kadar ağdan hep basit şeyler gönderdik: `int`, `float`, `bool`, `Vector3`. Bir oyuncunun **adı** bir yazı. Adı ve rengi **birlikte** göndermek istersek de kendi veri tipimiz gerekiyor. Bu derste iki şey öğreneceksin:
1. Yazıyı ağdan göndermek için `string` yerine **`FixedString32Bytes`** kullanmak.
2. Kendi `struct`'ını ağdan gönderilebilir yapmak: **`INetworkSerializable`**.

## Başlamadan önce
- [1.5 – NetworkVariable](../../../Module01_NGOBasics/1_5_NetworkVariable/Docs/README.tr.md): `Value`, `OnValueChanged`, sadece sunucu yazar.
- [1.6 – RPC](../../../Module01_NGOBasics/1_6_RPC/Docs/README.tr.md): `[Rpc(SendTo.Server)]`.
- [2.1 – Connection Approval](../../2_1_Connection_Approval/Docs/README.tr.md): client'tan gelene güvenme.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **FixedString32Bytes** | Boyutu sabit bir yazı. 32 baytlık yer var, 3'ü uzunluk bilgisine ve sondaki boş bayta gider, **en fazla 29 bayt** yazı sığar. Ayrıca 64, 128, 512, 4096 baytlık olanları da var. |
| **Bayt ≠ harf** | Yazı UTF-8 olarak saklanır. İngilizce harfler 1 bayt, **Türkçe harfler (ç ğ ı ö ş ü) 2 bayt**. "Ali" = 3 bayt, "Ağır" = 6 bayt. |
| **CopyFromTruncated** | Yazıyı FixedString'e kopyalar. Sığmayan kısmı **keser**, hata vermez. Kestiyse `CopyError.Truncation` döner. |
| **new FixedString32Bytes(yazı)** | Sığmazsa editörde **ArgumentException** fırlatır. (Kır adımı.) |
| **INetworkSerializable** | Kendi struct'ına "beni böyle yaz, böyle oku" diyen arayüz. Tek metot: `NetworkSerialize`. Hem NetworkVariable'da hem RPC parametresinde çalışır. |
| **NetworkSerialize** | Aynı metot hem gönderirken (yazma) hem alırken (okuma) çalışır. Alanların **sırası** iki tarafta aynı olmalı. |
| **IEquatable** | NetworkVariable yeni değerin eskisiyle aynı olup olmadığına `Equals` ile bakar. Aynıysa ağa hiçbir şey göndermez. |

### Kendi tipimiz: PlayerCard
```csharp
public struct PlayerCard : INetworkSerializable, IEquatable<PlayerCard>
{
    public FixedString32Bytes Name;  // ad
    public byte ColorIndex;          // renk numarası (0-4)

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Name);        // önce ad
        serializer.SerializeValue(ref ColorIndex);  // sonra renk
    }
    ...
}
```

### Akış: oyuncu adını değiştiriyor
```
Sahibi:  panelde ad yazar + renk seçer + "Gönder"
         card.Name.CopyFromTruncated(yazı)   → sığmayan kısım kesilir
         SetCardRpc(card)                    → kart sunucuya gider (NetworkSerialize ile yazılır)
Sunucu:  boş ad mı? → "Oyuncu N" · renk numarası geçerli mi? → düzelt
         Card.Value = card                   → NetworkVariable değişti
         ↓ ağ (herkese, sonradan gelenlere de)
Herkes:  OnValueChanged → başının üstündeki ad ve küpün rengi değişir
```

## Nasıl çalıştırılır
1. `Scenes/2_4_Player_Names.unity` sahnesini aç. Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. Her küpün üstünde `Oyuncu 0 (id 0)`, `Oyuncu 1 (id 1)` yazar. Bu adları sunucu verdi.
3. Sağ üstte **senin** kartının paneli var. Panel her pencerede sadece o pencerenin oyuncusu için çıkar.

### Deney 1: Adını ve rengini değiştir
Client'ta yazı kutusuna bir ad yaz (ör. `Ali`), **Yeşil**'e bas, **Gönder** (ya da Enter).
- İki pencerede de client küpünün üstünde `Ali` yazar, küp yeşil olur.
- Host Console'u: `[2.4] Oyuncu 1: kart değişti Oyuncu 1 (renk 1) → Ali (renk 2)`.
- Ad ve renk **tek bir paket** olarak gitti: ikisi aynı anda değişti.

### Deney 2: Bayt sayısı
Yazı kutusunun altındaki satıra bak: `Bayt: 3 / 29 (harf: 3)`.
- `Ali` yaz: 3 harf, 3 bayt.
- `Çağrı` yaz: 5 harf, **8 bayt** (Ç, ğ, ı 2'şer bayt).
- 15 tane `ğ` yaz: 15 harf, 30 bayt → `← SIĞMAZ`. **Gönder**: panelde `Ad 29 bayta sığmadı, kesildi`. Küpün üstünde 14 tane `ğ` görünür. Yarım harf kalmaz, kesme harf sınırında yapılır.

### Deney 3: Aynı kartı tekrar gönder
Hiçbir şeyi değiştirmeden tekrar **Gönder**.
- Host Console'u: `Sunucu: oyuncu 1 aynı kartı gönderdi, değişiklik yok → ağa bir şey gitmez`.
- Biz bunu kodda kendimiz kontrol ediyoruz. Ama yazmasak da NetworkVariable `Equals` ile bakar ve aynı değer için ağa bir şey göndermez. `IEquatable`'ı bu yüzden yazdık.

### Deney 4: Sonradan katılan oyuncu
Client'ta **Shutdown**. Host'ta adını ve rengini değiştir. Client'ta tekrar **Client**.
- Yeni client host'un **güncel** adını ve rengini hemen görür. Kart bir NetworkVariable olduğu için spawn ile birlikte geliyor (1.5).
- Client yeni bir id ile girdi, adı yine `Oyuncu 2` oldu: sunucu her yeni oyuncuya varsayılan ad veriyor.

## Kır
1. Client'ta 29 bayttan uzun bir ad yaz (ör. 15 tane `ğ`). Satırda `← SIĞMAZ` yazmalı.
2. Yazı kutusundan çık (Enter **değil**, boş bir yere tıkla), sonra **[U]**'ya bas.
3. Bu sefer ad kesilmeden `new FixedString32Bytes(ad)` ile çevrilmeye çalışılıyor:
   - Panel: `KIR: ArgumentException, kart GÖNDERİLMEDİ (Console'a bak)`
   - Console'da kırmızı hata: `ArgumentException: FixedString32Bytes: Truncation while copying "ğğğ..."`
   - Ad hiçbir pencerede değişmez.
4. Kısa bir ad yazıp tekrar **[U]**: sığdığı için normal gönderilir.

Ders: FixedString'in yeri sınırlı. Kullanıcının yazdığı bir şeyi koyarken **CopyFromTruncated** kullan ya da önce uzunluğu kontrol et. Bu hatayı yakalamasaydık o karede kodun geri kalanı da çalışmazdı.

## Kod turu
**`PlayerCard.cs`**: kendi tipimiz.
- `NetworkSerialize`: önce `Name`, sonra `ColorIndex`. NGO aynı metodu yazarken de okurken de çağırır.
- `Equals` / `GetHashCode`: NetworkVariable'ın "değişti mi?" kontrolü için.

**`NamePlayer.cs`**: oyuncu.
- `Card`: `NetworkVariable<PlayerCard>`. Sadece sunucu yazar.
- `OnNetworkSpawn`: sunucu varsayılan kartı yazar (`Oyuncu N`). Herkes `OnValueChanged`'e abone olur ve o anki kartı hemen uygular.
- `SendCard`: `CopyFromTruncated` ile kartı hazırlar, `SetCardRpc` ile gönderir.
- `SendCardBroken`: [U] kır tuşu, `new FixedString32Bytes(...)`.
- `SetCardRpc` (sunucuda çalışır): boş adı ve renk numarasını düzeltir, aynı kart değilse `Card.Value`'ya yazar.
- `OnCardChanged`: küpün rengi ve GameObject'in adı.
- `DrawPanel`: sahibinin paneli. Butonlar en üstte, sabit yerde.

## Tuzaklar
- NetworkVariable'da `string` kullanmak: `string` boyutu sabit olmayan bir tip, NetworkVariable için FixedString kullan. (RPC parametresi olarak `string` çalışır, ama ad gibi kalıcı bir değer NetworkVariable'da durmalı.)
- **Harf sayısını bayt sayısı sanmak**: 20 harflik Türkçe bir ad 29 bayta sığmayabilir.
- `new FixedString32Bytes(kullanıcıYazısı)`: uzun yazıda hata fırlatır. `CopyFromTruncated` kullan.
- `NetworkSerialize`'da bir alanı **unutmak**: o alan hiç gönderilmez, karşı tarafta hep varsayılan değer (0, boş) kalır.
- Yazma ve okuma sırasının farklı olması (ör. `if` ile bir alanı sadece bazen yazmak): karşı taraf baytları yanlış alana okur, veri bozulur.
- `IEquatable`'ı yanlış yazmak: `Equals` hep `true` dönerse NetworkVariable hiçbir değişikliği göndermez.
- Client'tan gelen kartı kontrol etmeden yazmak: boş ad, olmayan bir renk numarası. Sunucu her zaman kontrol eder (2.1).

## Önceki / Sonraki
[← 2.3 – Ağ Üzerinden Sahne Yönetimi](../../2_3_Network_Scenes/Docs/README.tr.md) · Sonraki: [2.5 – NetworkList: skor tablosu →](../../2_5_NetworkList_Scoreboard/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
