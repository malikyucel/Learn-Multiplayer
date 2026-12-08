# 1.4 – Sahiplik Bayrakları ve Oyuncu Hareketi

> **Modül 1 – NGO Temelleri** · Sahne: `Scenes/1_4_Ownership_PlayerMovement.unity` · Scriptler: `Scripts/OwnerMovement.cs`, `Scripts/OwnershipBadge.cs` · Prefab: `Prefabs/OwnershipPlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Her makinede herkesin bir kopyası var (1.3). Peki klavyeye basınca **hangi küp** hareket etmeli? Bu derste `IsOwner` ile sadece kendi oyuncunu kontrol etmeyi ve hareketi **NetworkTransform** ile diğer makinelere taşımayı öğreneceksin.

## Başlamadan önce
- [1.3 – NetworkObject ve Yaşam Döngüsü](../../1_3_NetworkObject_Lifecycle/Docs/README.tr.md): spawn, `OnNetworkSpawn`, "her makinede her oyuncunun kopyası var".

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Owner (sahip)** | Bir NetworkObject'in sahibi olan client. Player prefab'ın sahibi onu bağlayan client'tır. Diğer nesnelerin varsayılan sahibi sunucudur. |
| **OwnerClientId** | Sahibin client id'si. **Her makinede aynı** değer: sahip 1 ise herkes "sahibi 1" görür. |
| **IsOwner** | "Bu kopyanın sahibi **ben** miyim?" Her makinede farklıdır, bir oyuncu için tek bir makinede true olur. |
| **IsLocalPlayer** | `IsOwner` + "bu benim player object'im". Player prefab'da IsOwner ile aynıdır. Sahibi olduğun bir silah ya da mermi için ise false olur. |
| **IsServer / IsClient / IsHost** | Bu **makinenin** rolü. Nesneye bağlı değildir: host'ta her nesnede üçü de true. |
| **NetworkTransform** | Pozisyon, rotasyon ve ölçeği yetkili (authority) taraftan diğerlerine kopyalar. |
| **Authority Mode** | NetworkTransform'da kimin yazabileceği: **Server** (sadece sunucu) ya da **Owner** (sadece sahip). |

### Tablo: host + 1 client, ekranda 2 küp
| Hangi makine | Küp | OwnerClientId | IsOwner | IsLocalPlayer |
|---|---|---|---|---|
| Host (id 0) | mavi | 0 | **True** | **True** |
| Host (id 0) | turuncu | 1 | False | False |
| Client (id 1) | mavi | 0 | False | False |
| Client (id 1) | turuncu | 1 | **True** | **True** |

`OwnerClientId` sütunu iki makinede de aynı. `IsOwner` her makinede farklı bir küpte true.

### Hareket akışı (Authority Mode = Owner)
```
Sahip makine: input oku → transform.position değiştir
        ↓ NetworkTransform (tick başına, sadece değişiklik varsa)
Diğer makineler: gelen pozisyona yumuşakça (interpolasyon) git
```
Scriptimiz ağa **hiçbir şey göndermez**. Senkronizasyonu tamamen NetworkTransform yapar.

## Nasıl çalıştırılır
1. Sahneyi aç ve Play'e bas.
2. Editörde **Host**'a, virtual player'da (Multiplayer Play Mode) **Client**'a bas.
3. Hangi pencere odaktaysa orada **WASD / ok tuşları** ile kendi küpünü hareket ettir. Diğer pencerede de hareket ettiğini gör.
4. Küplerin üstündeki etiketleri iki pencerede karşılaştır. Console'daki `[1.4]` logları da aynı bayrakları yazar.

## Kod turu
**`OwnerMovement.cs`**
- `OnNetworkSpawn()`: Başlangıç pozisyonunu **sadece sahip** belirler (id'ye göre yana kaydırarak). Diğerleri pozisyonu NetworkTransform'dan alır.
- `Update()`: Önce `IsSpawned`, sonra `if (!IsOwner) return;`. Dersin özü bu tek satır.
- Input System'deki `Keyboard.current` kullanılıyor (ağla bir ilgisi yok).
- `[I]` ve `[N]` tuşları kır modunu açıp kapatır (aşağıda). Tuşları sadece sahip olunan küp dinler, sağ üstteki paneli de o çizer.

**`OwnershipBadge.cs`**
- Renk ağdan gelmiyor: her makine `OwnerClientId`'den **aynı rengi kendisi hesaplıyor**. Aynı girdiyle çalışan deterministik kod senkronizasyon gerektirmez.
- `OnGUI()` küpün üstüne bayrakları yazar (`WorldToScreenPoint` ile).

**Prefab:** `NetworkObject` + `NetworkTransform` (**Authority Mode = Owner**) + iki script.

## Kır
Kır adımları **Play içinde tuşla** açılıp kapanır. Prefab'ı değiştirmen gerekmez. Sağ üstteki panel durumu gösterir. Ayar **sadece o pencerede** geçerlidir.

Host ve client bağlıyken **host penceresinde** dene:

1. **[I]: IsOwner kontrolünü kapat.** WASD'ye bas. **Yine sadece kendi küpün hareket eder.** Neden? Script turuncu küpü de oynatıyor. Ama turuncu küpün sahibi sen değilsin. O küpte NetworkTransform **her karede** pozisyonu sahibinden (client'tan) gelen değerle ezer, hem de ekran çizilmeden önce. Yani yazdığın değer bir kare bile görünmez.
   → Ders: Authority = Owner olduğu için NetworkTransform seni korudu.
2. **[N]: Diğer küpteki NetworkTransform'u da kapat** (I açık kalsın). WASD'ye bas. Şimdi host penceresinde **iki küp birlikte** hareket eder. Client penceresine bak: orada turuncu küp **yerinde duruyor**. İki ekran artık farklı şey gösteriyor. İşte senkronizasyon olmadan "herkes kendi dünyasında" durumu bu.
3. **[N]'ye tekrar bas:** NetworkTransform açılır ve turuncu küp, sahibinden gelen gerçek pozisyona geri döner (en geç client onu tekrar oynattığında).
4. **[I]'ye tekrar bas:** Normale döndün.

**Neden prefab'daki kutu çalışmadı?** Play sırasında Inspector'dan değiştirdiğin şey sadece editör penceresini etkiler, virtual player ayrı bir Unity kopyasıdır. Play'den önce prefab'ı değiştirirsen de virtual player'ın yeni hâli yüklemesi gerekir. Yüklemezse iki taraf farklı ayarla çalışır ve sunucu client'ı reddeder ("disconnected by server"). Bu yüzden kır adımlarını tuşa bağladık.

**İleri adım (isteğe bağlı): Authority Mode = Server.** Play'i durdur, prefab'da `NetworkTransform → Authority Mode = Server` yap, Multiplayer Play Mode'da virtual player'ı kapatıp aç, tekrar başlat. Host kendi küpünü oynatabilir. Client kendi küpünü **hiç oynatamaz**, çünkü artık yetki sunucuda. Bunu çözmek için client'ın input'u sunucuya RPC ile göndermesi gerekir (ileriki ders). Bitince `Owner`'a geri al ve virtual player'ı yine kapatıp aç.

## Tuzaklar
- `IsOwner` değerini `Awake` veya `Start` içinde okumak (bkz. 1.3). `Update` içinde önce `IsSpawned` kontrolü yap.
- `IsServer` / `IsHost` değerini "bu benim küpüm mü" diye kullanmak: bunlar **makinenin** rolü, nesnenin değil. Host'ta her küpte true döner.
- Owner authority demek **client'a güvenmek** demektir: hileci bir client pozisyonunu istediği yere ışınlayabilir. Öğrenmek ve co-op için uygun. Rekabetçi oyunda sunucu yetkili hareket gerekir.
- Hem scriptten hem NetworkTransform'dan aynı nesneyi farklı tarafta yazmak. Kural: pozisyonu **sadece authority** yazar.
- Prefab'ı `DefaultNetworkPrefabs` listesine eklemeyi unutmak (NGO genelde otomatik ekler, emin olmak için kontrol et).

## Önceki / Sonraki
[← 1.3 – NetworkObject ve Yaşam Döngüsü](../../1_3_NetworkObject_Lifecycle/Docs/README.tr.md) · Sonraki: 1.5 – NetworkVariable
