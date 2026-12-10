# 2.3 – Ağ Üzerinden Sahne Yönetimi (NetworkSceneManager)

> **Modül 2 – Bağlantı ve Oturum** · Sahneler: `Scenes/2_3_Lobby.unity` (**bunu aç**), `2_3_ArenaA`, `2_3_ArenaB`, `2_3_Bonus` · Scriptler: `Scripts/SceneLab.cs`, `SceneBall.cs`, `SceneTag.cs`, `ScenePlayer.cs` · Prefab'lar: `Prefabs/ScenePlayer.prefab`, `Prefabs/SceneBall.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Şimdiye kadar her ders tek bir sahnede geçti. Gerçek oyunda lobi, harita 1, harita 2 gibi sahneler arasında geçiş olur. Sahneyi **herkes için aynı anda** değiştirmek gerekir: host Arena A'ya geçerken client lobide kalırsa iki oyuncu farklı dünyalarda olur. Bu derste sunucunun sahneyi değiştirmesini ve client'ların onu otomatik takip etmesini öğreneceksin.

## Başlamadan önce
- [1.3 – NetworkObject Yaşam Döngüsü](../../../Module01_NGOBasics/1_3_NetworkObject_Lifecycle/Docs/README.tr.md): `OnNetworkSpawn` / `OnNetworkDespawn`.
- [1.7 – Spawn ve Despawn](../../../Module01_NGOBasics/1_7_Spawn_Despawn/Docs/README.tr.md): `Spawn()`.
- [1.8 – Sahiplik Değiştirme](../../../Module01_NGOBasics/1_8_Ownership_Change/Docs/README.tr.md): sahneye önceden konmuş (in-scene placed) NetworkObject'ler.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **NetworkSceneManager** (`nm.SceneManager`) | NGO'nun sahne yöneticisi. Ağ başlayınca oluşur. NetworkManager'daki **Enable Scene Management** kutusu açık olmalı. |
| **LoadScene(ad, Single)** | Eski sahneleri kaldırıp yenisini yükler. **Sadece sunucu** çağırır, client'lar otomatik takip eder. |
| **LoadScene(ad, Additive)** | Yeni sahneyi mevcut sahnenin **yanına** ekler. |
| **UnloadScene(scene)** | Additive eklenen sahneyi herkesten kaldırır. Adı değil, yüklü `Scene`'i ister. |
| **SceneEventProgressStatus** | `LoadScene`'in dönüşü. `Started` = başladı. Diğerleri neden başlamadığını söyler (`ServerOnlyAction`, `InvalidSceneName`, `SceneEventInProgress`...). |
| **OnSceneEvent** | Sahne olaylarının hepsi: `Load`, `LoadComplete`, `LoadEventCompleted`, `Unload`, `Synchronize`... |
| **Synchronize** | Oyuna **sonradan** giren client, sunucuda o an açık olan sahneleri yükler. |
| **destroyWithScene** | `Spawn(destroyWithScene: true)`: Single sahne değişiminde yok olur. `false` (varsayılan): yeni sahneye taşınır. Oyuncular `false`. |
| **DontDestroyOnLoad** | NetworkManager kendini buraya koyar, sahne değişince yok olmaz. Üstündeki scriptler de (ConnectionPanel, SceneLab). |

### Akış: host Arena A'ya geçiyor
```
Sunucu: LoadScene("2_3_ArenaA", Single) → Started
        Load (sunucu)     → oyuncular ve kalıcı objeler geçici olarak DontDestroyOnLoad'a taşınır
        Lobby kalkar, ArenaA yüklenir
        LoadComplete (sunucu)
        ↓ ağ: "ArenaA'yı yükle"
Client: Load → kendi Lobby'sini kaldırır, ArenaA'yı yükler → LoadComplete
        ↓ ağ: "yükledim"
Sunucu: LoadComplete (client 1)
        LoadEventCompleted → herkes bitirdi, Bitiren: [0,1]
```

### Sahne düzeni
| Sahne | İçinde ne var? | Zemin |
|---|---|---|
| `2_3_Lobby` | NetworkManager (+ ConnectionPanel + SceneLab), kamera, ışık | Gri |
| `2_3_ArenaA` | Kamera, ışık, **Arena A işareti** (in-scene NetworkObject) | Mavi |
| `2_3_ArenaB` | Kamera, ışık, **Arena B işareti** | Kırmızı |
| `2_3_Bonus` | Sadece sarı platform + **Bonus işareti** (Additive eklenir, kamera/ışık yok) | Sarı |

## Nasıl çalıştırılır
1. **`2_3_Lobby`** sahnesini aç (diğerleri değil!). Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. İki pencerede de gri zemin (Lobi). Sağ üstteki 2.3 panelinde "Aktif sahne" ve "Yüklü sahneler" yazar.

### Deney 1: Herkesle birlikte sahne değiştir
Host panelinde **Arena A (Single)**'ya bas.
- **İki pencere de** mavi zemine geçer. Küpler de geldi.
- Host panelinde sırayla: `sunucu: 2_3_ArenaA YÜKLENİYOR (Single)`, `sunucu: 2_3_ArenaA yükledi`, `client 1: 2_3_ArenaA yükledi`, `HERKES 2_3_ArenaA yükledi. Bitiren: [0,1]`.
- Client panelinde kendi `YÜKLENİYOR` / `yükledi` satırları ve en sonda sunucunun gönderdiği `HERKES ... yükledi` satırı. Diğer client'ların olaylarını sadece sunucu görür.
- Console: `'Arena A işareti' spawn oldu`. Sahneye önceden konmuş obje, sahnesi yüklenince kendiliğinden spawn oldu.

### Deney 2: Başka bir arenaya
**Arena B (Single)**: iki pencere kırmızıya geçer. Console: `'Arena A işareti' despawn oldu`, `'Arena B işareti' spawn oldu`. Single = eski sahne gider.

### Deney 3: Sahne ekle / çıkar (Additive)
**Bonus ekle (Additive)**: iki pencerede de arenanın arkasında sarı bir platform belirir. Panel: `Yüklü sahneler: 2_3_ArenaB, 2_3_Bonus`. Arena gitmedi, yanına eklendi.
**Bonus çıkar (Unload)**: platform iki pencereden de kalkar.

Bonus ekliyken **Arena A (Single)**'ya basarsan Bonus da gider: Single, Additive sahneleri de kaldırır.

### Deney 4: Hangi obje sahneyle gider?
Host'ta **Kalıcı top** (beyaz) ve **Sahneyle giden top** (kırmızı) bas. Sonra arena değiştir.
- Beyaz top yeni arenada **duruyor**. (`destroyWithScene: false`, oyuncular gibi.)
- Kırmızı top **yok oldu**. Console: `Top despawn oldu (sahneyle gider)`.

### Deney 5: Sonradan katılan oyuncu
Client'ta **Shutdown**. Host'ta arenayı değiştir, bir iki top bırak. Sonra client'ta tekrar **Client**.
- Client'ın penceresi en son kaldığı sahnede duruyordu (Shutdown sahneyi geri almaz). Bağlanınca **otomatik olarak** host'un o anki arenasına geçer, topları ve host'u görür.
- Client paneli: `SENKRONİZASYON başladı (sonradan katıldı)`, sonra `senkronizasyon bitti`. Host paneli: `client 2: senkronizasyon bitti`.

## Kır
**Client penceresinde** **[L]**'ye bas. Client, Arena B'yi kendisi yüklemeye çalışır.
- Client paneli: `KIR: client LoadScene(2_3_ArenaB) → ServerOnlyAction`
- Client Console'unda NGO uyarısı: `[ServerOnlyAction][Load] Clients cannot invoke the LoadScene method!`
- Hiçbir pencerede sahne değişmez.

Ders: Spawn (1.7) ve sahiplik (1.8) gibi, **sahne değiştirmek de sunucunun işi**. Client bir sahneye geçmek isterse RPC ile ister (1.6), sunucu karar verir.

## Kod turu
**`SceneLab.cs`** (NetworkManager objesinde, düz MonoBehaviour)
- `Start`: `OnServerStarted` / `OnClientStarted`'a abone olur. `nm.SceneManager` ağ başlamadan `null`, o yüzden `OnSceneEvent`'e başlama anında abone oluyoruz (`SubscribeSceneEvents`).
- `OnSceneEvent`: olay türüne göre panele yazar. Sunucu her client'ın `LoadComplete`'ini görür, client sadece kendisininkini.
- `LoadSingle` / `LoadBonus` / `UnloadBonus`: `LoadScene` ve `UnloadScene`. Dönen durumu `Son:` satırına yazar.
- `SpawnBall`: top yaratır, `Persistent` değişkenini spawn'dan önce yazar, `Spawn(destroyWithScene: !persistent)`.
- `Update`: client'ta [L] kır tuşu.

**`SceneTag.cs`**: in-scene placed işaretler. Spawn / despawn olunca hangi sahnede olduğunu loglar.
**`SceneBall.cs`**: `NetworkVariable<bool> Persistent` → renk ve etiket.
**`ScenePlayer.cs`**: renk + WASD + `id N` etiketi. Kamera sahneyle değiştiği için `Camera.main`'i her seferinde kontrol eder.

## Tuzaklar
- Ağ oturumu sırasında Unity'nin kendi `SceneManager.LoadScene`'ini kullanmak: sadece o pencere değişir, diğerleri eski sahnede kalır. Her zaman `nm.SceneManager.LoadScene`.
- Sahneyi **Build Settings**'e eklemeyi unutmak: `InvalidSceneName` ve Console'da hata.
- **NetworkManager'ın olduğu sahneyi tekrar yüklemek**: ikinci bir NetworkManager oluşur. Bu yüzden Lobi'ye geri dönme butonu yok. Genelde NetworkManager ayrı bir başlangıç sahnesinde durur ve o sahne bir daha yüklenmez.
- Bir sahne olayı bitmeden yenisini başlatmak: `SceneEventInProgress` döner, ikincisi olmaz.
- Additive sahneye kamera ve ışık koymak: iki kamera, iki ışık olur.
- Sahneyle birlikte gitmesi gereken objeyi `destroyWithScene: false` ile spawn etmek (ya da tersi).
- `Camera.main`'i bir kere alıp saklamak: sahne değişince eski kamera yok olur.

## Önceki / Sonraki
[← 2.2 – Bağlantı Kopması](../../2_2_Disconnect_Reconnect/Docs/README.tr.md) · Sonraki: [2.4 – Oyuncu adı: kendi veri tiplerin →](../../2_4_Player_Names/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
