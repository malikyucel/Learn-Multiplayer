# 2.5 – NetworkList: Skor Tablosu

> **Modül 2 – Bağlantı ve Oturum** · Sahne: `Scenes/2_5_NetworkList_Scoreboard.unity` · Scriptler: `Scripts/ScoreEntry.cs`, `Scripts/Scoreboard.cs`, `Scripts/ScorePlayer.cs` · Prefab: `Prefabs/ScorePlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
`NetworkVariable` **tek bir değer** tutar. Skor tablosu ise bir **liste**: her oyuncu için bir satır. Oyuncular gelir (satır eklenir), puan alır (satır değişir), çıkar (satır silinir). Bu derste:
1. **`NetworkList<T>`** ile herkesin gördüğü bir liste tutmayı,
2. **`OnListChanged`** ile listedeki her değişikliği yakalamayı,
3. Sonradan katılan oyuncunun listeyi **olaysız** aldığını ve bunun neyi bozduğunu öğreneceksin.

## Başlamadan önce
- [1.5 – NetworkVariable](../../../Module01_NGOBasics/1_5_NetworkVariable/Docs/README.tr.md): sadece sunucu yazar, `OnValueChanged` sadece sonraki değişikliklerde çağrılır.
- [2.4 – Oyuncu adı](../../2_4_Player_Names/Docs/README.tr.md): `FixedString32Bytes`, `INetworkSerializable`, `IEquatable`.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **NetworkList&lt;T&gt;** | Ağ üzerinden eşitlenen bir liste. Varsayılan: herkes okur, **sadece sunucu yazar**. |
| **T'nin şartları** | `unmanaged` (içinde `string`, class, dizi olamaz → ad için `FixedString`) ve `IEquatable<T>`. |
| **Değişiklik gönderir** | Puan değişince bütün liste değil, sadece "1. satır şu oldu" gider. |
| **OnListChanged** | Liste her değiştiğinde herkeste çağrılır. Ne olduğu `Type` (Add, Insert, Remove, RemoveAt, Value, Clear), hangi satır `Index`, yeni değer `Value`, eski değer `PreviousValue` (sadece Value'da). |
| **Spawn'da gelen liste** | Sonradan katılan oyuncu listenin **tamamını** spawn ile alır. Bunun için **OnListChanged çağrılmaz**. (1.5'teki `OnValueChanged` ile aynı kural.) |
| **Satırı değiştirmek** | Satır bir struct: `var e = Scores[i]; e.Score++; Scores[i] = e;` Geri yazmadan hiçbir şey gitmez. |
| **Sahnede duran NetworkObject** | Skor tablosu bir oyuncuya ait değil. Sahneye konmuş bir NetworkObject'te duruyor, sahibi sunucu. Host başlayınca kendiliğinden spawn olur. |

### Satır tipimiz: ScoreEntry
```csharp
public struct ScoreEntry : INetworkSerializable, IEquatable<ScoreEntry>
{
    public ulong ClientId;            // satır kimin?
    public FixedString32Bytes Name;   // string değil (unmanaged olmalı)
    public int Score;
    ...
}
```

### Liste nerede ve nasıl oluşturulur
```csharp
public class Scoreboard : NetworkBehaviour
{
    // Alanın tanımında oluştur. OnNetworkSpawn'da "new" yapma.
    public NetworkList<ScoreEntry> Scores = new NetworkList<ScoreEntry>();
}
```

### Akış
```
Oyuncu bağlanır     → sunucu: Scores.Add(satır)         → herkeste OnListChanged(Add)
Oyuncu parayı alır  → sunucu: Scores[i] = yeni satır    → herkeste OnListChanged(Value)
Oyuncu çıkar        → sunucu: Scores.RemoveAt(i)        → herkeste OnListChanged(RemoveAt)
Yeni oyuncu girer   → bütün liste spawn ile gelir        → OnListChanged YOK
```

## Nasıl çalıştırılır
1. `Scenes/2_5_NetworkList_Scoreboard.unity` sahnesini aç. Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. Sağ üstte **skor tablosu**, sağ altta **OnListChanged** kutusu (o pencerede gelen son 8 olay) var.
3. Sarı dönen bir **para** var. WASD ile üstüne yürü: puanın 1 artar, para başka yere gider.

### Deney 1: Satır ekleme ve silme
- Host'u başlat. Host'un olay kutusu: `Add [0] Oyuncu 0: 0`.
- Client'ı başlat. Host'ta: `Add [1] Oyuncu 1: 0`. Tabloda iki satır.
- Client'ta **Shutdown**. Host'ta: `RemoveAt [1] Oyuncu 1: 0`. Satır silindi.

### Deney 2: Puan almak (Value olayı)
Herhangi bir pencerede parayı al.
- İki pencerenin olay kutusunda da: `Value [0] Oyuncu 0: 0 → 1` gibi bir satır.
- Parayı **sunucu** veriyor: her kare oyuncuların yerine bakıyor, para yakınındaysa puanı artırıyor. Client "ben aldım" demiyor.
- Satırı `ClientId` ile buluyoruz (`IndexOf(clientId)`), index'i bir yerde saklamıyoruz. Satırlar silinince index'ler kayar.

### Deney 3: Sonradan katılan oyuncu
Host birkaç puan alsın. Sonra Client'ı başlat (ya da Shutdown + Client).
- Client'ın tablosunda host'un satırı ve puanı **hemen** var.
- Ama client'ın olay kutusunda host'un satırı için hiçbir olay yok. Sadece kendi satırı: `Add [1] Oyuncu 1: 0`.
- Client Console'u: `[2.5] Spawn: Scores.Count = 1 ...`. Host'un satırı spawn ile geldi, olaysız.
- Bu yüzden tablo her karede **`Scores` listesinin kendisinden** çiziliyor. Sadece olaylara güvenseydik ne olurdu? Kır adımında.

### Deney 4: Listeyi kendi ekranında sırala, ağda değil
Tablo puana göre sıralı görünüyor. Ama bu sıralama **sadece ekranda**: `Scores`'un bir kopyası sıralanıyor, ağ listesi aynı kalıyor.
- Client parayı birkaç kez alsın ki host'tan önde olsun. Host'ta **[O]**: listeyi **sunucuda** sırala.
- Panel: `[O] Sunucuda sıralandı: 2 Value olayı gitti`. Olay kutusunda iki `Value` satırı: iki satır yer değiştirdi.
- Tekrar **[O]**: `0 Value olayı`. Liste zaten sıralı, aynı değeri yazınca olay gitmez (`IEquatable` sayesinde).
- Ders: listeyi ağda sıralamak, yeri değişen her satır için ağa bir mesaj demek. 10 oyuncu = 10'a kadar olay. Ekranda sıralamak bedava.

### Deney 5: Sıfırla
Host'ta **[R]**: herkesin puanı 0.
- Panel: `[R] Sıfırlandı: N Value olayı gitti`. N = puanı 0 **olmayan** satır sayısı. Zaten 0 olan satır için olay gitmez.

### Deney 6: Client listeye yazmaya çalışıyor
Client'ta **[Y]**: client kendisi `Scores.Add(...)` ile 999 puanlı bir "Hileci" satırı eklemeye çalışır.
- Client Console'unda kırmızı hata: `... |Scores| Write permissions (Server) for this client instance is not allowed!`
- Panel: `Scores.Count hâlâ 2`. Hiçbir pencerede satır eklenmedi.
- NetworkVariable'daki gibi: varsayılan olarak sadece sunucu yazar. Client puan istiyorsa RPC ile sunucuya sormalı, karar sunucunun.

## Kır
Her pencerede **[K]**: tablo artık `Scores`'tan değil, **sadece OnListChanged olaylarıyla kurulan bir kopyadan** çizilir. ("Her olayda kendi listemi güncellerim" diyen bir kod gibi.) Panelde kırmızı `Gösterim: KIR` yazar. Tekrar [K] ile geri dönersin.

1. Host'u başlat, host parayı 2-3 kez alsın. Sonra Client'ı başlat.
2. **Host'ta [K]**: tablo aynı. Host listeyi en baştan beri izliyordu, bütün olayları gördü. Hata host'ta **görünmez**.
3. **Client'ta [K]**: host'un satırı **yok**, sadece `Oyuncu 1`. Altta: `Scores.Count = 2 · kopya = 1 satır`.
4. Client parayı alsın: olay kutusunda `!! Kopya: Value [1] uygulanamadı, kopyada 1 satır var`. Puan gerçek listede arttı, kopyada artmadı.
5. Host parayı alsın: `Value [0]` olayı geldi. Kopyanın 0. satırı client'ın kendi satırıydı, şimdi **host'un satırı** oldu. Client'ın tablosunda kendi adı kayboldu!

Ders: OnListChanged sadece **değişiklikleri** söyler, başlangıçtaki listeyi söylemez. Kendi kopyanı tutacaksan `OnNetworkSpawn`'da önce `Scores`'un o anki halini kopyala, sonra olaylarla güncelle. Daha kolayı: ekranı her seferinde `Scores`'tan çiz.

## Kod turu
**`ScoreEntry.cs`**: bir satır. `ClientId`, `Name` (FixedString), `Score`. `NetworkSerialize` + `Equals`.

**`Scoreboard.cs`**: sahnedeki `Scoreboard` nesnesinde (NetworkObject + bu script + çocuk `Coin`).
- `Scores`: `NetworkList<ScoreEntry>`, alanın tanımında oluşturuldu.
- `CoinPos`: paranın yeri, `NetworkVariable<Vector3>`.
- `OnNetworkSpawn`: herkes `OnListChanged`'e abone olur. Sunucu `OnClientConnectedCallback` / `OnClientDisconnectCallback`'e abone olur ve o an bağlı olanları ekler. (Sahnedeki nesne oturumlar arasında yok olmadığı için sunucu eski satırları önce temizler.)
- `AddPlayer` / `OnClientDisconnected`: `Add` ve `RemoveAt`.
- `IndexOf(clientId)`: satırı `ClientId` ile bulur.
- `AddPoint`: kopyala → değiştir → geri yaz.
- `CheckPickups` (sadece sunucu): oyunculara bakar, parayı kim aldı karar verir.
- `ResetScores` [R], `SortOnServer` [O]: sunucu deneyleri. [Y]: client yazma denemesi.
- `OnScoresChanged`: olay kutusuna ve Console'a yazar, kopyayı günceller.
- `ApplyToEventCopy`: Kır adımının kopyası. Uygulayamadığı olayı `!!` ile yazar.
- `DrawTable`: `Scores`'u (ya da kopyayı) **kendi ekranı için** sıralayıp çizer.

**`ScorePlayer.cs`**: WASD ile yürüyen küp. Puanı oyuncu tutmuyor, tablo tutuyor.

## Tuzaklar
- `NetworkList`'i `OnNetworkSpawn`'da ya da `Awake`'ten sonra `new` yapmak: NGO listeyi spawn'dan önce tanımalı. **Alanın tanımında** oluştur.
- `NetworkList<string>` ya da içinde `string` olan struct: derlenmez, T `unmanaged` olmalı. `FixedString` kullan.
- `Scores[i].Score++` yazmak: struct'ın kopyası değişir, listeye bir şey yazılmaz (C# buna derleme hatası verir). Kopyala, değiştir, **geri yaz**.
- Satırın index'ini saklamak: biri çıkınca index'ler kayar. Satırı bir kimlikle (`ClientId`) bul.
- Ekranı sadece `OnListChanged` ile kurmak: sonradan katılanlarda eksik kalır (Kır adımı). Host'ta hata görünmez, dikkat.
- Listeyi ağda sıralamak: yer değiştiren her satır bir mesaj. Ekranda sırala.
- `Remove(satır)` satırı **değerine** göre arar: satırın tam aynısını (ad + puan) vermen gerekir. Kimliğe göre silmek için `IndexOf` + `RemoveAt` kullan.
- Client'ın listeye yazması: izin yok, hata verir. Sunucuya RPC ile sor.

## Önceki / Sonraki
[← 2.4 – Oyuncu Adı](../../2_4_Player_Names/Docs/README.tr.md) · Sonraki: [3.1 – Sunucu yetkili hareket →](../../../Module03_Gameplay/3_1_Server_Authoritative_Movement/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
