# 1.5 – NetworkVariable

> **Modül 1 – NGO Temelleri** · Sahne: `Scenes/1_5_NetworkVariable.unity` · Scriptler: `Scripts/NetVarPlayer.cs`, `Scripts/NetVarLessonPanel.cs` · Prefab: `Prefabs/NetVarPlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
1.4'te pozisyonu NetworkTransform hazır olarak senkronize ediyordu. Peki **skor, can, renk** gibi kendi verilerini nasıl senkronize edersin? Cevap: **NetworkVariable**. Bu derste bir değişkeni ağa açmayı, **kimin yazabileceğini** belirlemeyi ve değer değişince haber almayı öğreneceksin.

## Başlamadan önce
- [1.4 – Sahiplik Bayrakları ve Oyuncu Hareketi](../../1_4_Ownership_PlayerMovement/Docs/README.tr.md): `IsOwner`, authority (yetki) fikri.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **NetworkVariable\<T\>** | Değeri değişince otomatik olarak diğer makinelere giden değişken. `T` bir değer tipi olmalı (`int`, `float`, `bool`, `Vector3`, `Color`, struct…). |
| **.Value** | Değeri okur ve yazar. Yazınca değişiklik bir sonraki ağ tick'inde gönderilir. |
| **Write Permission** | Kim yazabilir? **Server** (varsayılan) ya da **Owner**. İzni olmayan yazarsa NGO hata loglar ve değer **değişmez**. |
| **Read Permission** | Kim okuyabilir? **Everyone** (varsayılan) ya da **Owner**. |
| **OnValueChanged** | Değer değişince çağrılan olay: `(eskiDeğer, yeniDeğer)`. |
| **Sonradan bağlanan (late join)** | Oturuma sonradan giren client, NetworkVariable'ların **güncel değerini** otomatik alır. Normal bir değişkende bu olmaz. |

### Bu derste üç değişken var
| Değişken | Tür | Kim yazar | Tuş |
|---|---|---|---|
| `score` | NetworkVariable\<int\> | **Owner** | Space |
| `localScore` | normal `int` | herkes kendi makinesinde | Space (score ile birlikte) |
| `colorIndex` | NetworkVariable\<int\> | **Server** (varsayılan) | C |

```csharp
// Sahip yazar, herkes okur
NetworkVariable<int> score = new NetworkVariable<int>(
    0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

// İzin vermezsen: sadece sunucu yazar
NetworkVariable<int> colorIndex = new NetworkVariable<int>(0);
```

### Altın kural: OnValueChanged + spawn'da ilk değeri uygula
`OnValueChanged` sadece değer **değiştiğinde** çalışır. Sonradan bağlanan client güncel değeri alır, ama bu ilk değer için **OnValueChanged çağrılmaz**. Bu yüzden:
```csharp
public override void OnNetworkSpawn()
{
    colorIndex.OnValueChanged += OnColorChanged; // bundan sonraki değişiklikler
    ApplyColor(colorIndex.Value);                // şu anki değer
}
```

## Nasıl çalıştırılır
1. Sahneyi aç ve Play'e bas.
2. Editörde **Host**'a, virtual player'da **Client**'a bas.
3. Aşağıdaki deneyleri yap. Küplerin üstündeki etiketleri iki pencerede karşılaştır.

### Deney 1: NetworkVariable vs normal int
Host penceresinde **Space**'e birkaç kez bas. Host'un kendi küpünde (etikette "BEN" yazan) `score` ve `localScore` birlikte artar. **Client penceresine bak:** o küpte `score` artmış, `localScore` hâlâ **0**. Normal değişken ağa gitmez.

Client penceresinde de Space'e bas: client'ın küpünde `score` iki ekranda da artar, çünkü yazma izni **Owner**.

### Deney 2: Sunucu yetkili değişken
Host penceresinde **C**'ye bas: host küpünün rengi değişir, iki ekranda da. Host sunucu olduğu için yazma izni var.

Client penceresinde **C**'ye bas: **hiçbir şey değişmez**. Etikette kırmızı "Yazma izni yok!" uyarısı çıkar. Virtual player'ın Console'unda NGO'nun hatası görünür: `Write permissions (Server) for this client instance is not allowed!`. Client'ın sunucu değişkenini değiştirmesi için sunucudan **istemesi** gerekir. Bu da bir sonraki dersin konusu: **RPC**.

### Deney 3: Sonradan bağlanan
Client'ı kapat (Shutdown). Host'ta C'ye basıp rengi değiştir, Space ile skoru artır. Sonra Client'ı tekrar bağla. Client, host küpünü **doğru renk ve skorla** görür. NetworkVariable güncel değeri yeni gelene de verir.

## Kır
Sağ üstteki panelde **[K]** var. Bu ayar sadece o pencerede geçerli ve **bağlanmadan önce** açılmalı.

1. Client'ı kapat. Host'ta **C** ile host küpünü gri olmayan bir renge getir.
2. **Client penceresinde** önce **[K]**'ye bas (panelde "KAPALI" yazmalı), sonra **Client**'a bas.
3. Client penceresinde host küpü **gri** görünür. Ama etikette `colorIndex` doğru sayıyı gösterir! Değer geldi, ama kimse onu uygulamadı: ilk değer için `OnValueChanged` çalışmaz.
4. Host'ta **C**'ye bir kez daha bas: client'ta renk düzelir, çünkü bu sefer gerçek bir **değişiklik** oldu ve `OnValueChanged` çalıştı.
5. Client'ı kapat, **[K]** ile ayarı geri aç, tekrar bağlan: renk baştan doğru gelir.

## Kod turu
**`NetVarPlayer.cs`**
- NetworkVariable'lar alan olarak **tanımlandığı yerde** oluşturuluyor (`readonly … = new …`). NGO bunları spawn sırasında bulur.
- `OnNetworkSpawn()`: `OnValueChanged`'a abone olur, ilk rengi uygular, sahibi küpü konumlandırır.
- `OnNetworkDespawn()`: aboneliği bırakır.
- `Update()`: sadece sahip tuş okur. C'de önce `CanClientWrite` ile izni kontrol edip uyarıyı açar, sonra yine de yazmayı dener ki NGO'nun hatasını gör.
- `OnGUI()`: etiket.

**`NetVarLessonPanel.cs`**: Düz `MonoBehaviour`. Ağa bağlanmadan önce de çalıştığı için [K] ayarını tutar.

**Prefab:** `NetworkObject` + `NetworkTransform` (Owner) + `NetVarPlayer`.

## Tuzaklar
- Sadece `OnValueChanged`'a güvenmek: sonradan bağlanan yanlış durumu görür. Spawn'da mevcut değeri bir kez uygula.
- `OnNetworkSpawn`'da abone olup `OnNetworkDespawn`'da çıkmamak.
- Client'ta varsayılan (Server) izinli değişkene yazmak: hata, değer değişmez.
- `Owner` yazma izni = client'a güvenmek. Rekabetçi oyunda skor, can gibi önemli değerleri sunucu yazmalı.
- `.Value` yerine değişkenin kendisine atama yapmaya çalışmak (`score = 5` olmaz, `score.Value = 5`).
- `string` ya da `List` gibi referans tipleri doğrudan kullanmak. Bunlar için `FixedString64Bytes` ve `NetworkList` var (ileriki derslerde).

## Önceki / Sonraki
[← 1.4 – Sahiplik Bayrakları ve Oyuncu Hareketi](../../1_4_Ownership_PlayerMovement/Docs/README.tr.md) · Sonraki: [1.6 – RPC →](../../1_6_RPC/Docs/README.tr.md)
