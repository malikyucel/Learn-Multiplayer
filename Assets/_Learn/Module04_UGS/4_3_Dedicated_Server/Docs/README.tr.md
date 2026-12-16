# 4.3 – Dedicated Server Build

> **Modül 4 – İnternet Üzerinden Oynamak (Unity Gaming Services)** · Sahne: `Scenes/4_3_Dedicated_Server.unity` · Scriptler: `Scripts/ServerBootstrap.cs`, `Editor/ServerBuildMenu.cs` · Oyuncu prefab'ı: 2.5'teki `ScorePlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Şimdiye kadar neredeyse hep **Host** kullandık: bir oyuncu hem oynuyor hem sunucuyu çalıştırıyordu. Bunun üç sorunu var:
1. **Host çıkınca oyun biter** (4.2 Deney 3).
2. **Host avantajı:** host'un ping'i 0. Diğerleri gecikmeli. Rekabetçi oyunda adil değil.
3. **Hile:** sunucu host'un bilgisayarında. Sunucu yetkili kod (3.1) host'u korumaz, çünkü sunucunun kendisi onun elinde.

**Dedicated server** bunları çözer: sunucu **kimsenin oyununda değil**, ayrı bir programdır. Ekranı yok, oyuncusu yok, sadece oyunu hesaplar. Gerçek oyunlarda bu program bir veri merkezindeki bilgisayarda çalışır, oyuncuların hepsi client'tır.

Bu derste:
- Sahne açılınca sunucu olduğunu anlayıp **kendi kendine** `StartServer` diyen bir script yazıyoruz (buton yok, çünkü ekran yok).
- Tek tıkla build alıyoruz, sunucuyu **penceresiz** çalıştırıyoruz, editörden ve build'den client olarak bağlanıyoruz.

## Başlamadan önce
- [1.1 – NetworkManager ve Başlatma Modları](../../../Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/README.tr.md): Host / Server / Client farkı.
- [3.1 – Sunucu yetkili hareket](../../../Module03_Gameplay/3_1_Server_Authoritative_Movement/Docs/README.tr.md): sunucu yetkili oyun. Dedicated server ile anlamı tamamlanıyor.
- Bu ders **Relay kullanmıyor**: sunucu bir IP ve portta bekler, client'lar doğrudan bağlanır. (Gerçek sunucular veri merkezindedir, port açıktır, Relay'e gerek yoktur.)

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Dedicated server** | Ayrı çalışan, oyuncusu ve ekranı olmayan sunucu programı. |
| **Headless** | "Kafasız": penceresiz, grafiksiz çalışmak. |
| **`-batchmode`** | Unity programını penceresiz başlatır. |
| **`-nographics`** | Grafik kartı hiç kullanılmaz (`SystemInfo.graphicsDeviceType` = `Null`). Sunucu ekranı olmayan bir makinede de çalışabilir. |
| **`-logFile -`** | Logları (Debug.Log) dosya yerine konsol penceresine yazar. Sunucunun tek "ekranı" bu loglar. |
| **Komut satırı argümanı** | `-port 7777` gibi. Aynı programı farklı ayarlarla başlatmak için. Kodda `Environment.GetCommandLineArgs()`. |
| **Dinleme adresi `0.0.0.0`** | "Bütün ağ kartlarından gelen bağlantıyı kabul et." `127.0.0.1` sadece aynı bilgisayardan bağlanmaya izin verir. |
| **`targetFrameRate`** | Sunucu saniyede kaç kare dönsün. Ekran yok, sınır koymazsan CPU'yu boşuna yer (Kır). |
| **Dedicated Server build hedefi** | Unity'nin ayrı build türü (`UNITY_SERVER`). Grafik, ses, shader'ları atar. Daha küçük ve hafif. Modül olarak ayrıca kurulur. |

### Bu projede iki yol
| | Normal Windows build + `-batchmode -nographics` | Dedicated Server build hedefi |
|---|---|---|
| Ekstra kurulum | Yok | Unity Hub > Add modules > **Windows Dedicated Server Build Support** |
| Pencere / grafik | Yok (argümanlarla kapatılıyor) | Yok (zaten yok) |
| Boyut | Grafik, shader, ses dahil (129 MB) | Bunlar atılır (bu projede 120 MB) |
| Aynı exe client olur mu | **Evet** | Hayır, sadece sunucu |
| Menü | **Learn > 4.3 Build Windows (server + client)** | **Learn > 4.3 Build Windows Dedicated Server (modül gerekli)** |

Ders önce birinci yolla anlatılıyor (modül gerekmez). İkinci yol en alttaki **"Dedicated Server build'inde neye bakmalı"** bölümünde. Kod ikisinde de aynı çalışır (`ServerBootstrap` ikisini de tanır).

## Nasıl çalıştırılır
1. Menüden **Learn > 4.3 Build Windows (server + client)**. Build birkaç dakika sürer. Bitince `Builds/4_3_Windows` klasörü açılır.
2. **`Server.bat`**'a çift tıkla. Siyah bir konsol penceresi açılır, Unity penceresi açılmaz. Loglar:
   ```
   [SERVER 15:28:35] Sunucu başlatılıyor. Port=7777  batchmode=True  grafik=Null  dedicated build=False
   [SERVER 15:28:40] Çalışıyor 5 sn | kare/sn=30 | oyuncu=0 | C# bellek=1 MB
   ```
   Sunucu her 5 saniyede bir "nabız" satırı yazar.
3. **Editörde** `Scenes/4_3_Dedicated_Server.unity` sahnesini aç, Play, **Client**. Sunucu penceresinde `Oyuncu bağlandı: id=1 toplam=1`.
4. **`Client.bat`** ile bir client daha aç (pencereli, ayrı program). O da **Client** dersin. `toplam=2`. İkisinde de iki küp, WASD ile yürüyün.
5. Sunucuyu kapatmak için konsol penceresinde **Ctrl+C**, ya da pencereyi kapat.

> Windows Güvenlik Duvarı "erişime izin ver" diye sorabilir. Sadece aynı bilgisayarda deniyorsan izin vermesen de çalışır. Aynı ağdaki başka bilgisayardan bağlanmak için izin ver.

### Deney 1: Sunucunun oyuncusu yok
- Host'ta host'un da bir küpü vardı. Burada sunucu `StartServer` ile başladı: **küpü yok**. Sahnede sadece client'ların küpleri var.
- İki client'ın ikisi de aynı gecikmeyle oynuyor. "Host avantajı" yok.

### Deney 2: Oyuncular gelir gider, sunucu kalır
- Editördeki client'ı durdur (Play'den çık). Sunucu: `Oyuncu ayrıldı ... toplam=1`. Diğer client oynamaya devam eder.
- İkisini de kapat. Sunucu `oyuncu=0` yazarak çalışmaya devam eder. Yeniden bağlanabilirsin. Host'ta bu mümkün değildi.

### Deney 3: Aynı ağdaki başka bilgisayar (isteğe bağlı)
- Sunucu bilgisayarının yerel IP'sini bul (PowerShell'de `ipconfig`, örn. `192.168.1.34`).
- Client tarafında bağlanılacak adres: NetworkManager nesnesi > **Unity Transport** > **Address**. Bunu sunucu bilgisayarının IP'si yapıp build al, `Builds/4_3_Windows` klasörünü diğer bilgisayara kopyala, `Client.bat` ile aç, **Client**.
- Bağlanabilmesinin sebebi sunucunun `0.0.0.0`'da dinlemesi. `127.0.0.1`'de dinleseydi sadece kendi bilgisayarından bağlantı kabul ederdi.

## Kır: Kare sınırını kaldır
1. Açık sunucu varsa kapat. **`Server_NoCap_KIR.bat`**'a çift tıkla (aynı program, `-nocap` argümanıyla).
2. Log:
   ```
   [SERVER] KIR: -nocap. Kare sınırı KAPALI. Görev Yöneticisi'nde CPU kullanımına bak.
   [SERVER] Çalışıyor 5 sn | kare/sn=31806 | oyuncu=0
   ```
   Saniyede **30 yerine ~30.000 kare**. Kimse bağlı değilken bile.
3. **Görev Yöneticisi** (Ctrl+Shift+Esc) → `LearnMultiplayer.exe`: CPU kullanımı yüksek. Normal `Server.bat` ile karşılaştır: neredeyse sıfır.
4. Neden: Ekranlı oyunda kare sayısını genelde ekran (vSync) sınırlar. Ekransız sunucuda bu sınır yok, Update döngüsü olabildiğince hızlı döner. Bu kadar sık dönmek oyunu daha iyi yapmaz: NGO zaten saniyede `TickRate` kadar (varsayılan 30) paket gönderir.
5. Gerçek hayatta bir makinede onlarca sunucu çalışır. Biri bütün çekirdeği yerse diğerleri yavaşlar, kiralık sunucu faturası da artar. Ders: sunucuda **`Application.targetFrameRate`'i mutlaka ayarla**, genelde TickRate ile aynı.

## Dedicated Server build'inde neye bakmalı
Modülü kurduktan sonra (Unity Hub > Add modules > **Windows Dedicated Server Build Support**, ardından **Unity'yi yeniden aç**) menüden **Learn > 4.3 Build Windows Dedicated Server (modül gerekli)**. Build `Builds/4_3_DedicatedServer` klasörüne gider. **Server.bat** ile aç. Bu projede ölçülen sonuçlar:

| | Normal build (`-batchmode -nographics`) | Dedicated Server build |
|---|---|---|
| Log ilk satır | `batchmode=True grafik=Null dedicated build=False` | `batchmode=True grafik=Null dedicated build=True` (**True**) |
| Başlatma | `-batchmode -nographics` yazmak **zorunda** | Argümansız da penceresiz açılır. Konsol programıdır. |
| Toplam boyut | 129 MB | 120 MB |
| Doku dosyaları (`*.resS`) | ~7.4 MB | **Yok** (atıldı) |
| Kare sınırı yokken (`-nocap`) | ~32.000 kare/sn | ~38.000 kare/sn. **Dedicated Server da kare sınırı koymaz.** |

Bakılacak önemli noktalar:
1. **Boyut farkı bu projede küçük.** Atılan şey grafik ve ses verisi (dokular, shader'lar, sesler). Burada dokular birkaç MB. Geri kalanın çoğu motor (`UnityPlayer.dll` ~35 MB) ve C# kodu (`Managed` ~39 MB, bütün paketler dahil). Gerçek bir oyunda dokular ve sesler GB'larca olur. Fark o zaman çok büyür, sunucu daha hızlı açılır, daha az RAM yer.
2. **`targetFrameRate` yine senin işin.** Dedicated Server hedefi kare sınırını otomatik koymuyor (ölçüm: ~38.000 kare/sn). `ServerBootstrap`'taki ayar şart.
3. **`UNITY_SERVER` ile kodu ayır.** `#if UNITY_SERVER ... #endif` içindeki kod **sadece** sunucu build'ine girer, `#if !UNITY_SERVER` içindeki kod sadece client'a. Sunucuya özel kontrolleri (hile denetimi, gizli ayarlar) client build'ine hiç koymamak için kullanılır. Client'ın elindeki exe'de olmayan kod okunamaz, değiştirilemez.
4. **Sunucu ve client artık iki ayrı build.** Dedicated Server exe'si client olarak açılamaz. Oyuncuya normal build gider, sunucu makinesine Dedicated Server build'i.
5. **Aynı port iki kez açılamaz.** Bu ders hazırlanırken 7777'de zaten bir sunucu açıktı, yenisi `StartServer BAŞARISIZ` dedi. `-port 7778` ile açılınca çalıştı. Bir makinede birden çok sunucu = her birine farklı port.
6. Açılışta `Built-in Resource Error: dereference potentially before ...` satırları görünebilir. Grafik verisi atıldığı için çıkan zararsız uyarılar.

## Kod turu
**`ServerBootstrap.cs`** (NetworkManager nesnesinde, ConnectionPanel'in yanında)
- `IsServerProcess`: `UNITY_SERVER` (Dedicated Server build) **ya da** `Application.isBatchMode` **ya da** `-server` argümanı. Değilse hiçbir şey yapmaz. Editörde ve client build'de normal ConnectionPanel çalışır.
- `Start`: `-port` argümanını okur, `SetConnectionData("127.0.0.1", port, "0.0.0.0")`, `targetFrameRate`, bağlantı olaylarına log, `StartServer`. Başarısızsa `Application.Quit(1)`: sunucu yarım halde açık kalmasın.
- `Update`: her 5 saniyede bir kare/sn, oyuncu sayısı ve bellek logu.

**`Editor/ServerBuildMenu.cs`**
- `BuildPipeline.BuildPlayer` ile sadece 4.3 sahnesini Windows için build eder. `subtarget`: `StandaloneBuildSubtarget.Player` (normal) ya da `Server` (Dedicated Server).
- Build klasörüne `Server.bat`, `Server_NoCap_KIR.bat`, `Client.bat` yazar. İçlerindeki argümanlara bak.

## Tuzaklar
- Sunucuda `Camera`, `Input`, UI gibi şeylere güvenmek. Sunucunun ekranı ve klavyesi yok. Oyun mantığını görselden ayır.
- `targetFrameRate` koymamak (Kır).
- Dinleme adresini `127.0.0.1` bırakmak: sunucu sadece kendi bilgisayarından bağlantı kabul eder.
- Aynı portta iki sunucu açmak: ikincisi `StartServer BAŞARISIZ` der. Farklı port ver: `-port 7778`.
- Sunucuda `Debug.Log` spam'i: loglar diske/konsola yazılır, saniyede yüzlerce satır sunucuyu yavaşlatır.
- Client'ın "Server" olarak başlatılabilmesi: buradaki exe her ikisi de olabiliyor. Dedicated Server build hedefi sunucu kodunu client'tan ayırmanın daha temiz yolu.
- Gerçek dünyada sunucuyu bir yere koymak gerekir: kendi kiraladığın bir sunucu (VPS) ya da oyun sunucusu barındırma servisleri. Sunucu Linux'ta çalışacaksa build hedefi **Linux Dedicated Server** olur.

## Önceki / Sonraki
[← 4.2 – Lobby / Sessions](../../4_2_Sessions/Docs/README.tr.md) · Bu müfredatın son dersi · [Tüm dersler](../../../README.tr.md)
