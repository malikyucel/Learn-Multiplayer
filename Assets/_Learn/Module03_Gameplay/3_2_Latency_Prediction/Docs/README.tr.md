# 3.2 – Gecikme ve Tahmin (Client Prediction)

> **Modül 3 – Oynanış** · Sahne: `Scenes/3_2_Latency_Prediction.unity` · Scriptler: `Scripts/PlayerState.cs`, `Scripts/PredictedPlayer.cs` · Prefab: `Prefabs/PredictedPlayer.prefab`
> **3.2b** (ek bölüm, aynı klasör) · Sahne: `Scenes/3_2b_Anticipation_Interpolation.unity` · Script: `Scripts/AnticipatedCar.cs` · Prefab: `Prefabs/AnticipatedCar.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
3.1'de yetkiyi sunucuya verdik, ama bedeli vardı: client tuşa bastıktan sonra sunucunun cevabını **bekliyordu**, küp geç kalkıyordu. Bu derste iki şeyi birlikte yapıyoruz:
1. **Tahmin (prediction):** Client beklemez, küpünü **hemen** kendisi yürütür. Sunucunun da aynı şeyi yapacağını "tahmin eder".
2. **Düzeltme (reconciliation):** Sunucunun cevabı gelince client tahminini kontrol eder. Yanlışsa küpü sunucunun dediği yere **çeker**.

Yetki hâlâ sunucuda. Client sadece beklemek yerine tahmin yürütüyor. Oyunlarda internet gidip gelince "geri atılmak" (rubber banding) tam olarak bu düzeltme.

## Başlamadan önce
- [3.1 – Sunucu Yetkili Hareket](../../3_1_Server_Authoritative_Movement/Docs/README.tr.md): girdi RPC ile gider, sunucu yürütür.
- [2.4 – Oyuncu Adı](../../../Module02_ConnectionSession/2_4_Player_Names/Docs/README.tr.md): `INetworkSerializable` ile kendi struct'ın.
- [3.1 öğrenci notları](../../3_1_Server_Authoritative_Movement/Docs/StudentNotes.tr.md): "araba sürerken geri atılmak" sorusu.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Tick** | Sabit aralıklı adım. Burada saniyede 30 (NetworkManager'daki Tick Rate). Client her tick bir girdi gönderir, sunucu her girdi için bir tick yürütür. |
| **Sıra numarası (seq)** | Her girdiye verilen numara: 1, 2, 3... Hangi girdinin sunucuya ulaştığını bununla takip ederiz. |
| **Tahmin** | Client girdiyi gönderirken küpü **aynı hareket koduyla** kendisi de yürütür. |
| **Bekleyen girdiler** | Gönderilmiş ama sunucunun "işledim" demediği girdiler. Panelde `yolda (onaysız)`. |
| **LastSeq** | Sunucunun "bu numaraya kadar işledim" demesi. `PlayerState` içinde, yer ile birlikte gelir. |
| **Düzeltme** | Sunucunun yerinden başla, hâlâ yolda olan girdileri **tekrar oynat**. Çıkan yer tahminle aynıysa sorun yok. Değilse küp oraya çekilir. |
| **Aynı kod** | Tahmin, sunucuyla **aynı** hareket kodunu kullanmalı (`Simulate`). Farklıysa her cevapta düzeltme gelir. |
| **Hayalet** | Panelde [G]. Küpünün üstündeki küçük gri küp: sunucunun bildiği yer. |

### Akış
```
Tick 41  Client: girdi (0,1) → seq 41 → küp HEMEN ilerler (tahmin) → bekleyenler: [41]      → SubmitInputRpc(41, (0,1))
Tick 42  Client: girdi (0,1) → seq 42 → küp ilerler                → bekleyenler: [41, 42]  → SubmitInputRpc(42, (0,1))
         Sunucu: 41'i işledi → State = { yer, LastSeq = 41 }
Tick 43  Client: State geldi: 41'i sil → bekleyenler: [42]
                 sunucunun yerinden başla + 42'yi tekrar oynat = düzeltilmiş yer
                 tahminle aynı mı? evet → hiçbir şey olmaz.  hayır → küp oraya çekilir.
```

### Neden NetworkTransform yok?
NetworkTransform sunucunun yerini her kare küpe yazar. Bu, client'ın tahminini anında siler. Bu derste yeri kendimiz `NetworkVariable<PlayerState>` ile taşıyoruz:
- **Kendi küpün (client):** tahmin edilen yerde.
- **Başkalarının küpü:** sunucunun yerine yumuşakça kayar.
- **Host'un kendi küpü:** sunucunun yeri. Host zaten sunucu, tahmine ihtiyacı yok.

(NGO'nun bu iş için hazır bir bileşeni de var: `AnticipatedNetworkTransform`. Önce fikri anlamak için kendimiz yazıyoruz. Hazır bileşen aşağıdaki [3.2b](#32b--anticipatednetworktransform-ve-interpolation) bölümünde.)

## Nasıl çalıştırılır
1. `Scenes/3_2_Latency_Prediction.unity` sahnesini aç. Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. Deneylerin hepsini **client** penceresinde yap. Host'un panelinde sadece kısa bir not var.
3. Kahverengi alan **çamur**: orada hız düşer.
4. Varsayılan ayarlar doğru olanlar: tahmin açık, düzeltme açık, client çamuru biliyor.

### Deney 1: Tahmin açık ve kapalı
Client'ta **[L]** ile 300 ms yapay gecikmeyi aç.
- **[P]** ile tahmini kapat ve yürü: 3.1'deki gibi küp geç kalkar, geç durur.
- **[P]** ile tahmini tekrar aç ve yürü: küp **hemen** hareket eder. Ama gri hayalet (sunucunun yeri) arkadan gelir. Durunca hayalet birkaç kare sonra yetişir.
- Panelde `yolda (onaysız)`: yürürken 10 civarı. 300 ms içinde 30 tick'lik hızda yaklaşık 9 girdi yolda kalıyor.

### Deney 2: İnternet kesildi (geri atılmak)
[L]'yi kapatabilirsin. Client'ta yürürken **[X]**'e bas ve **yürümeye devam et**: 2 saniye boyunca girdiler sunucuya hiç gitmez.
- Senin küpün ilerlemeye devam eder (tahmin). Gri hayalet **durur**: sunucuya girdi gitmiyor.
- Panelde `kaybolan` artar, `yolda` büyür. Host penceresinde client'ın küpü yerinde durur.
- 2 saniye bitince küpün hayaletin yanına **geri çekilir**. Client Console'u: `[3.2] Düzeltme: tahmin ... m yanlıştı, küp sunucunun dediği yere çekildi` (2 saniyede ne kadar yürüdüysen o kadar).
- Kaybolan girdiler bir daha gelmez. Sunucu daha büyük numaralı bir girdi işleyince client onları listeden atar, onlarsız tekrar hesaplar. Senin araba hikayendeki geri atılma budur.

### Deney 3: Çamuru bilmeyen client
Client'ta **[L]** açık olsun, sonra **[M]** ile "client çamuru biliyor"u **hayır** yap. Çamura gir.
- Küp çamurda **yine yavaşlar**. Bu doğru! Client tahmininde çamur yok, ama düzeltme her tick küpü sunucunun yerine bağlıyor. Sunucu çamuru bildiği için küp sunucunun hızıyla, yani yavaş ilerliyor. Sunucuyu geçemiyorsun.
- Farkı görmek için **çamurun içinde** W'ye bas, sonra **bırak**: küp ileri kayar, sonra yaklaşık 1 m **geri çekilir**. Client "tam hızla gittim" diye tahmin etmişti, sunucu "çamurdaydın, o kadar gidemedin" dedi.
- Panelde `Düzeltme sayısı` çamurda yürürken her tick artar, `son düzeltme` büyür.
- **[M]** ile tekrar **evet** yap ve aynısını dene: bırakınca küp olduğu yerde durur, geri çekilme yok. Çamurda düzeltme sayısı artmaz.
- [M]'nin tahmini gerçekten değiştirdiğini en net Kır adımında görürsün: düzeltme kapalıyken client çamurda hiç yavaşlamaz.

Ders: Tahmin ancak sunucuyla **aynı kodu** çalıştırırsa doğru çıkar. Sunucunun bildiği bir şeyi (çamur, duvar, hız değişikliği) client bilmiyorsa her cevapta düzeltme gelir.

## Kır
Düzeltmeyi kapat: client tahminine güvenir, sunucuyu dinlemez.

1. Client'ta **[K]**: düzeltme `KAPALI (KIR)`. **[M]** ile çamuru bilmesin.
2. Çamurdan geç: küpün hayaletten **öne geçer** ve geri gelmez. `Tahmin ↔ sunucu farkı` büyür ve öyle kalır.
3. Host penceresine bak: client'ın küpü **başka bir yerde**. İki oyuncu aynı oyunda farklı dünyalar görüyor (desync).
4. Ya da **[X]** ile interneti kes ve yürü: kesinti bitince küp geri çekilmez, fark kalıcı olur.
5. **[K]** ile düzeltmeyi tekrar aç ve biraz yürü: küp sunucunun yerine çekilir, iki pencere yine aynı şeyi gösterir.

Ders: Tahmin tek başına "client'a güvenmek"tir. Düzeltme olmadan sunucu yetkisi ekranda hiçbir işe yaramaz.

## Kod turu
**`PlayerState.cs`**: sunucunun cevabı. `Position` (sunucudaki yer) + `LastSeq` (kaçıncı girdiye kadar işlendi).

**`PredictedPlayer.cs`**
- `Simulate(pos, girdi, dt, çamuruBiliyor)`: ortak hareket kodu. Sunucu da tahmin de bunu çağırır. Çamur, hız, saha kenarı burada.
- `OnTick` (sahibi, her tick): girdiyi okur, `seq` verir. Host ise doğrudan `ProcessInput`. Client ise: tahmin açıksa `predictedPos`'u yürütür, girdiyi `pending`'e ekler, sonra gönderir. [X] kesikse girdiyi atar, [L] açıksa bekletir.
- `ProcessInput` (sunucu): eski numaraları reddeder, girdinin boyunu 1'e indirir (3.1), `Simulate` ile yürütür (çamuru hep bilir), `State`'i yazar.
- `OnServerState` (client, State gelince): `LastSeq`'e kadar olanları `pending`'den siler. Düzeltme açıksa sunucunun yerinden başlayıp `pending`'i tekrar oynatır, farkı ölçer, `predictedPos`'u düzeltir.
- `Update`: kendi küpün `predictedPos`'ta, başkalarınınki sunucunun yerine yumuşakça kayar, hayalet sunucunun yerinde.

**Prefab**: `PredictedPlayer.prefab`'da NetworkTransform **yok**.

## Tuzaklar
- Tahminde sunucudan **farklı** kod ya da farklı `dt` kullanmak: her cevapta düzeltme gelir, durunca küp geri çekilir (Deney 3).
- Hareketi `Update`'te `Time.deltaTime` ile yapmak: her bilgisayarın FPS'i farklı, sunucu aynı sonucu bulamaz. Sabit tick kullan.
- Tahmin edilen küpe NetworkTransform koymak: sunucunun yeri her kare tahminin üstüne yazılır.
- Düzeltme yapmamak: desync (Kır adımı).
- Düzeltmeyi anında "ışınlama" ile yapmak: biz öyle yaptık ki görünsün. Gerçek oyunlar küçük farkları birkaç karede yumuşatır, sadece büyük farkta ışınlar.
- Host'ta test etmek: host'ta tahmin hiç çalışmaz, gecikmesi yok. Hep client'ta dene.
- Girdiyi her tick göndermek trafik demek (saniyede 30 RPC). Biz dururken göndermiyoruz. Gerçek oyunlar birkaç girdiyi bir pakette ve "unreliable" gönderir.

---

## 3.2b – AnticipatedNetworkTransform ve interpolation

Yukarıda tahmini elle yazdık. NGO'nun hazır bileşeni `AnticipatedNetworkTransform` aynı işi NetworkTransform'un içinde yapıyor. Bu bölüm iki soruyu tek sahnede gösteriyor:

1. **Sürücü:** Araba sunucuda yürüyor. Ben beklemeden nasıl akıcı sürerim? → **Anticipation** (tahmin).
2. **Yolcu:** Arkadaşım arabayı sürüyor, ben içindeyim. Neden araba bana düşük FPS gibi kesik geliyor? → **Interpolation** (ara doldurma).

### Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **`AnticipatedNetworkTransform`** | NetworkTransform'un tahmin yapabilen hali. Yetki yine sunucuda (Authority Mode: Server). |
| **`AnticipateMove(yer)`** | Client: "Sunucu beni birazdan buraya koyacak" der ve arabayı **hemen** oraya koyar. |
| **`AuthoritativeState`** | Sunucunun gönderdiği son yer. Gri hayalet [G] bunu gösterir. |
| **`PreviousAnticipatedState`** | Sunucunun yeri gelmeden hemen önce ekranda olan yer. |
| **`OnReanticipate(rtt)`** | Sunucudan yeni yer gelince çağrılır. NGO arabayı **önce** sunucunun yerine koyar. Burada bir şey yapmazsan orada kalır (ışınlanma). `rtt` = gidiş-dönüş süresi. |
| **`Smooth(nereden, nereye, süre)`** | İki yer arasında verilen sürede kay. Interpolation bununla. |
| **Tick 10** | Bu sahnede NetworkManager'ın Tick Rate'i **10**. Farkı abartmak için düşürdük: yer bilgisi saniyede sadece 10 kez gelir. |

### Akış
```
Sürücü (client, kendi arabası):
  Her kare:  W basılı → AnticipateMove(yer + hareket) → araba HEMEN ilerler. Hareketi "geçmiş" listesine yaz.
             Girdi değişince SubmitInputRpc(girdi) → sunucu arabayı yürütür (3.1 gibi).
  Sunucudan yer gelince (OnReanticipate):
             NGO arabayı sunucunun yerine koydu. Ama o yer ESKİ (rtt kadar geriden).
             yeni tahmin = sunucunun yeri + son rtt içindeki hareketlerim (sunucu bunları henüz görmedi)
             AnticipateMove(yeni tahmin)  → araba olduğu yerde devam eder, geri gitmez.

Yolcu (client, başkasının arabası):
  Sunucudan yer gelince (OnReanticipate):
     [I] kapalı: hiçbir şey yapma → araba yeni yere ışınlanır → saniyede 10 zıplama = 10 FPS gibi
     [I] açık:   Smooth(önceki yer, yeni yer, 1 tick) → her karede araya yer doldurulur → akıcı
```

İkinci kısım 3.2'deki "bekleyen girdileri tekrar oynat" fikrinin aynısı. Tek fark: girdileri numarayla (seq) değil, **zamanla** sayıyoruz ("son rtt saniyesindeki hareketlerim").

### Nasıl çalıştırılır
1. `Scenes/3_2b_Anticipation_Interpolation.unity` sahnesini aç. Play. Editörde **Host**, virtual player'da **Client**.
2. Arabaların etiketinde `10/sn` yazar: o arabanın yeri sana saniyede kaç kez geliyor.

### Deney 1: Yolcu (senin araba sorun)
1. **Client**'ta **[C]**: yolcu kamerası açılır, kamera host'un arabasına yapışır.
2. **[I]** ile interpolation'ı **kapat**. **Host**'ta WASD ile sür.
3. Client'ta görüntü kesik kesik: araba saniyede 10 kez zıplıyor. Panelde ekranın 60+ FPS ama yer bilgisi saniyede 10 kez geliyor. Kamera arabaya bağlı olduğu için bütün görüntü zıplıyor.
4. **[I]** ile tekrar **aç**: aynı 10 güncelleme, ama araba aradaki karelerde yumuşakça kayıyor. Görüntü akıcı.
5. **[G]** ile hayaleti göster: interpolation açıkken araba hayaletin biraz **arkasında**. Bu bedeli: yumuşatmak için en fazla 1 tick (100 ms) geriden göstermek.

### Deney 2: Sürücü (anticipation)
1. **Client**'ta **[C]** kapalı olsun. **[L]** ile 300 ms yapay gecikmeyi aç.
2. **[P]** ile tahmini **kapat** ve sür: araba geç kalkar, kesik kesik gider (sadece sunucunun yeri geldikçe), geç durur. 3.1'deki gibi.
3. **[P]** ile **aç**: araba tuşa basar basmaz gider, akıcı. Gri hayalet (sunucunun yeri) arkadan gelir, durunca yetişir.
4. Panelde `ileri bakış` ≈ 300 ms + rtt: tahmin, sunucunun yerini bu kadar ileri taşıyor. `son hata` küçük kalıyor (birkaç cm).

### Kır
Yeniden tahmini kapat: `OnReanticipate` bir şey yapmasın.

1. Client'ta **[L]** açık, **[P]** açık. **[K]**: `Yeniden tahmin: KAPALI (KIR)`.
2. Dur, sonra W'ye bas: araba hemen kalkar, ama ilk sunucu cevabında yaklaşık **2 m geri** zıplar.
3. Sürmeye devam et: araba artık hayaletin hemen önünde, yani 300 ms **geriden** gidiyor. Tahmin var ama boşa gidiyor.
4. W'yi **bırak**: araba durmaz, kendi kendine yaklaşık 2 m daha ilerler. Sunucu yoldaki girdileri hâlâ işliyor.
5. Neden: NGO her güncellemede arabayı sunucunun (eski) yerine koyuyor. Biz "henüz görmediği hareketlerimi" geri eklemezsek tahmin her seferinde silinir.
6. **[K]** ile tekrar aç: kalkışta geri zıplama ve bırakınca kayma biter.

Ders: `AnticipatedNetworkTransform` tahmini **saklamaz**. Her sunucu cevabında silinir. `OnReanticipate`'te yeniden kurmak senin işin.

### Kod turu
**`AnticipatedCar.cs`**
- `Update` (sunucu): her arabayı son girdisiyle yürütür. Yer sadece sunucuda hesaplanıyor. Client'taki tahmin sadece "ekranda" ve her güncellemede düzeltiliyor, bu yüzden burada sabit tick şart değil.
- `OwnerClientUpdate` (sürücü client): girdi değişince RPC, sonra `AnticipateMove` ve hareketi `history`'e yazar.
- `OnReanticipate`:
  - Sahibi: `sunucunun yeri + son (rtt + gecikme + yarım tick) içindeki hareketler`. Küçük hatayı yarıya böler (yumuşak), büyük hatada direkt gider.
  - Başkası: [I] açıksa `Smooth(PreviousAnticipatedState, AuthoritativeState, 1 tick)`.
- `LateUpdate`: [C] açıksa kamerayı başkasının arabasına yapıştırır.

**Prefab**: `AnticipatedCar.prefab` = NetworkObject + `AnticipatedNetworkTransform` (Authority Mode **Server**, Interpolate **kapalı**, rotasyon/ölçek senkronu kapalı) + `AnticipatedCar`.

### Tuzaklar
- `AnticipatedNetworkTransform`'ta NetworkTransform'un kendi Interpolate'ini açmak: tahminle kavga eder. Inspector'da bu yüzden gizli. Yumuşatmayı `Smooth` ile yap.
- `OnReanticipate`'i boş bırakmak ve her kare `AnticipateMove` çağırmak: Kır adımı (geri zıplama, geriden gitme).
- Sunucu tarafında `OnReanticipate` beklemek: sadece client'ta çağrılır. Sunucu zaten yetkili.
- Interpolation bedava değil: başkalarını hep biraz geçmişte görürsün. Nişan alan oyunlarda bu yüzden sunucu "geçmişe bakıp" vuruş kontrol eder (lag compensation).
- Tick'i düşürmek trafiği azaltır ama interpolation'ı daha çok geriye iter. Biz 10 yaptık ki görünsün. Normalde 30-60.

---

## Önceki / Sonraki
[← 3.1 – Sunucu Yetkili Hareket](../../3_1_Server_Authoritative_Movement/Docs/README.tr.md) · Sonraki: [3.3 – NetworkAnimator →](../../3_3_NetworkAnimator/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
