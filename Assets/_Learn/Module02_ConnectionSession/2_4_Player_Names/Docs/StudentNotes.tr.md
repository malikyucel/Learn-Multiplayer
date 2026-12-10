# 2.4 – Oyuncu Adı: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "INetworkSerializable'ın farklı bir tipini görmüştüm. Farkı ne, ne için kullanılır?"

Büyük ihtimalle **`INetworkSerializeByMemcpy`**'yi gördün. İkisi de "kendi struct'ımı ağdan göndermek istiyorum" sorusunun cevabı, ama işi farklı yapıyorlar.

### INetworkSerializable: "nasıl yazılacağını ben söylerim"
Derste kullandığımız. Bir metot yazıyorsun, alanları **tek tek** sen yazıyorsun:
```csharp
public struct PlayerCard : INetworkSerializable
{
    public FixedString32Bytes Name;
    public byte ColorIndex;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Name);
        serializer.SerializeValue(ref ColorIndex);
    }
}
```

### INetworkSerializeByMemcpy: "hafızadaki halimi olduğu gibi kopyala"
İçi **boş** bir arayüz, sadece bir etiket. Metot yazmıyorsun:
```csharp
public struct HitInfo : INetworkSerializeByMemcpy
{
    public Vector3 Point;
    public float Damage;
    public byte WeaponId;
}
```
NGO struct'ın hafızadaki baytlarını **olduğu gibi** kopyalayıp gönderir (memcpy = memory copy). Karşı taraf da baytları aynen geri koyar.

### Farkları
| | INetworkSerializable | INetworkSerializeByMemcpy |
|---|---|---|
| Kod yazmak | `NetworkSerialize` metodunu sen yazarsın | Hiçbir şey yazmazsın, sadece etiket |
| Neyi gönderir? | Sadece senin yazdığın alanları | Struct'ın **tamamını**, her baytını |
| İçinde ne olabilir? | Her şey: FixedString, dizi, başka INetworkSerializable, `if` ile koşullu alanlar | Sadece **sabit boyutlu basit değerler** (int, float, Vector3, byte, enum, FixedString). `string`, dizi, liste, class **olamaz** |
| Hız | Biraz daha yavaş (her alan ayrı yazılır) | En hızlısı (tek seferde kopyalanır) |
| Boyut | Gerektiği kadar. FixedString'in sadece **kullanılan** kısmı gider: "Ali" = uzunluk + 3 bayt | Her zaman tam boyut. FixedString32Bytes "Ali" olsa da 32 baytın hepsi gider |
| Yanlış kullanırsan | Bir alanı unutursan o alan gitmez | İçine referans/işaretçi koyarsan bozuk veri gider. NGO bunu **kontrol etmez**, sorumluluk sende |

### Ne zaman hangisi?
- **INetworkSerializeByMemcpy**: küçük, sabit, sık gönderilen veriler. İçinde yazı yok, hepsi sayı. Örnek: vuruş bilgisi (nokta, hasar, silah no), input (yön, zıplama, ateş), bir hücrenin koordinatı.
- **INetworkSerializable**: içinde yazı (FixedString) olan, boyutu değişebilen, bazı alanları bazen gönderilen veriler, ya da baytları kendin kontrol etmek istediğin her şey. Örnek: oyuncu kartı (ad + renk), envanter, sohbet mesajı.

Bizim `PlayerCard` neden INetworkSerializable? İçindeki ad genelde kısa ("Ali" = 3 bayt). Memcpy ile her seferinde 32 baytın hepsi giderdi. INetworkSerializable ile sadece kullanılan kısım gidiyor. Ayrıca derste `NetworkSerialize`'ı görmek istedik.

### İki tip, iki ortak nokta
- İkisi de hem `NetworkVariable<T>` hem RPC parametresinde çalışır.
- NetworkVariable'da kullanacaksan ikisinde de `IEquatable<T>` yazmak iyi olur. NetworkVariable "değişti mi?" kontrolünü `Equals` ile yapar.

### Başka yollar da var (şimdilik bilmen gerekmiyor)
NGO'nun hata mesajında da geçiyor, ileride karşına çıkarsa:
- **`ForceNetworkSerializeByMemcpy<T>`**: değiştiremediğin bir struct'ı (başka bir kütüphanenin) memcpy ile göndermek için sarmalayıcı.
- **`UserNetworkVariableSerialization<T>`**: hiç dokunamadığın bir tip için okuma/yazma kodunu dışarıdan vermek.
