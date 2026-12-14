# 3.1 – Sunucu Yetkili Hareket

> **Modül 3 – Oynanış** · Sahne: `Scenes/3_1_Server_Authoritative_Movement.unity` · Script: `Scripts/ServerMovePlayer.cs` · Prefab: `Prefabs/ServerMovePlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
1.4'te her oyuncu kendi küpünü **kendisi** yürütüyordu. NetworkTransform'un yetkisi **Owner**'daydı ve client "ben buradayım" diyordu. Sunucu buna inanıyordu. Hile yapan bir client "ben buradayım" derken istediği yeri söyleyebilirdi.

Bu derste yetkiyi sunucuya veriyoruz:
- Client sadece **girdisini** gönderir: "W'ye basıyorum".
- Küpü **sunucu** yürütür ve yeni yeri herkese dağıtır.
- Sunucu girdiyi kontrol eder: tuşlarla mümkün olmayan bir girdi gelirse düzeltir.

Bunun bir bedeli de var: client'ın kendi küpü artık **gecikmeli** hareket eder. Bunu da göreceksin.

## Başlamadan önce
- [1.4 – Sahiplik ve Oyuncu Hareketi](../../../Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.tr.md): `IsOwner`, NetworkTransform.
- [1.6 – RPC](../../../Module01_NGOBasics/1_6_RPC/Docs/README.tr.md): `[Rpc(SendTo.Server)]`.
- [2.1 – Connection Approval](../../../Module02_ConnectionSession/2_1_Connection_Approval/Docs/README.tr.md): client'tan gelene güvenme.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Yetki (authority)** | Bir şeyin doğru değerine kimin karar verdiği. Burada: küpün yeri. |
| **NetworkTransform: Owner** | Sahibi küpü yürütür, yeri herkese o gönderir (1.4). Hızlı hissettirir, hileye açık. |
| **NetworkTransform: Server** | Küpü sunucu yürütür, yeri herkese sunucu gönderir. Client `transform.position`'a yazsa bile bir sonraki güncellemede sunucunun yeri üstüne yazılır. |
| **Girdi (input)** | Client'ın gönderdiği tek şey: "hangi yöne gitmek istiyorum" (W/A/S/D → `Vector2`). |
| **Girdiyi kontrol etmek** | Tuşlardan gelen girdinin boyu en fazla 1'dir. Daha büyük gelirse ya hile ya hata: sunucu 1'e indirir. |
| **RTT (round-trip time)** | Bir mesajın sunucuya gidip cevabının geri gelmesi için geçen süre. Client tuşa basar → girdi sunucuya gider → sunucu yürütür → yeni yer geri gelir. Arada en az bir RTT var. |

### Akış
```
Client (sahibi):  W'ye bastı → girdi (0, 1) değişti → SubmitInputRpc((0, 1))
                  ↓ ağ (yarım RTT)
Sunucu:           girdi kontrolü: boyu ≤ 1 mi? → serverInput = (0, 1)
                  her kare: transform.position += yön * hız * deltaTime   (sahanın dışına çıkamaz)
                  NetworkTransform (Server) yeni yeri gönderir
                  ↓ ağ (yarım RTT)
Herkes:           küp yürüyor. Sahibi de dahil: o da yerini sunucudan öğreniyor.
```

### Girdiyi sadece değişince gönder
Client her kare RPC göndermiyor, sadece girdi **değişince** gönderiyor: tuşa basınca bir kez, bırakınca bir kez. Sunucu son girdiyi saklıyor ve tuş bırakılana kadar küpü yürütmeye devam ediyor. Panelde `RPC sayısı`'na bak: W'ye 3 saniye basılı tutmak sadece 2 RPC.

## Nasıl çalıştırılır
1. `Scenes/3_1_Server_Authoritative_Movement.unity` sahnesini aç. Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. Sağ üstteki panel sadece kendi küpün için çıkar.
3. WASD ile yürü.

### Deney 1: Host ve client farkı
- **Host'ta** yürü: küp tuşa bastığın anda hareket eder. Host aynı zamanda sunucu, girdisi ağa çıkmıyor.
- **Client'ta** yürü: küp biraz geç kalkar ve biraz geç durur. Girdi sunucuya gidip yeni yer geri gelene kadar bekliyorsun. Panelde `RTT` değerine bak. Aynı bilgisayarda olduğun için çok küçük, ama NetworkTransform'un yumuşatması da (interpolation) bir miktar gecikme ekliyor.
- Bu "host avantajı": host'un gecikmesi sıfır, client'larınki değil.

### Deney 2: Yapay gecikme
Client'ta **[L]**: girdi 300 ms bekletilip öyle gönderilir. İnternetten uzak bir sunucuya oynuyormuşsun gibi.
- Yürü: küp tuşa bastıktan belirgin şekilde sonra kalkar, bıraktıktan sonra da bir süre yürümeye devam eder.
- Sunucu yetkili hareketin bedeli bu. **3.2**'de bunu "tahmin" (prediction) ile çözeceğiz: client sunucuyu beklemeden kendi küpünü yürütür, sonra sunucuyla düzeltir.
- (Not: Bu ders sadece gidişi geciktiriyor. Gerçekte dönüş yolu da gecikir.)

### Deney 3: RPC sayısı
Client'ta W'ye birkaç saniye basılı tut, bırak. `RPC sayısı` 2 arttı. Şimdi W ile D'ye sırayla bas-bırak: her değişiklikte 1 artar. Her kare gönderseydik 60 FPS'te saniyede 60 RPC olurdu.

## Kır
Hız hilesi: hile yapan bir client'ın girdisi 1 değil **5** gönderdiğini düşün.

1. Client'ta **[H]**: hız hilesi açık (panelde kırmızı `AÇIK`). Yürü.
   - Küp **normal hızda** yürür.
   - Host Console'u: `[3.1] Sunucu: oyuncu 1 5.0 boyunda girdi yolladı → 1'e indirildi`.
   - Sunucu girdinin boyuna baktı, tuşlarla bu kadar büyük bir girdi gönderilemeyeceğini bildiği için düzeltti.
2. Host'ta **[V]**: sunucunun girdi kontrolünü kapat (panelde kırmızı `KAPALI (KIR)`).
3. Client'ta yürü: küp **5 kat hızlı** gider. İki pencerede de. Sunucu client'a inandı, hile **gerçekten** işe yaradı.
   - Sahanın kenarında yine durur: kenar kuralı hâlâ sunucuda ve kapatmadık.
4. Host'ta tekrar **[V]**: kontrol açılır, hileli client yine normal hızda yürür.

Ders: Yetki sunucuda olsa bile sunucu client'tan gelen girdiyi **kontrol etmezse** hile yine işe yarar. Sunucu yetkisi "kontrol edebileceğin bir yer" verir, kontrolü yine sen yazarsın.

## Kod turu
**`ServerMovePlayer.cs`**
- `OnNetworkSpawn`: başlangıç yerini **sunucu** seçer.
- `OwnerUpdate` (sadece sahibi): WASD'yi okur, girdiyi hazırlar. [H] açıksa 5 ile çarpar. Girdi değiştiyse `Send` (ya da [L] açıksa `delayed` listesine koyar, 300 ms sonra gönderir).
- `SubmitInputRpc` (sunucuda çalışır): `serverValidates` açıksa boyu 1'den büyük girdiyi `ClampMagnitude` ile 1'e indirir, log basar. Sonra `serverInput`'a yazar.
- `ServerUpdate` (sadece sunucu): her kare `serverInput` yönünde yürütür, sahanın kenarında durdurur.
- `DrawPanel`: girdi, RPC sayısı, RTT (`NetworkTransport.GetCurrentRtt`), [L] [H] [V] durumları.

**Prefab**: `ServerMovePlayer.prefab`'daki NetworkTransform'un **Authority Mode**'u **Server**. 1.4'teki prefab'da Owner'dı. Bu dersin en önemli ayarı.

## Tuzaklar
- NetworkTransform'u **Owner**'da bırakıp sunucuda yürütmek: yetki sahibinde olduğu için sunucunun yazdığı yer gönderilmez, hatta sunucuda da her kare sahibinden gelen yer üstüne yazılır. Client'ın küpü hiç yürümez.
- Client'ta `transform.position`'a yazmak: yetki sunucudaysa bir sonraki güncellemede sunucunun yeri üstüne yazılır. Etkisi görünmez bile.
- Girdiyi her kare RPC ile göndermek: çok gereksiz trafik. Değişince gönder. (Ama gerçek oyunlarda girdi her tick gönderilir ve paket kaybına karşı tekrar edilir. Bu, tahmin konusuyla birlikte gelir.)
- Girdiyi kontrol etmemek: boyu, yönü, ne sıklıkla geldiği. Sunucu yetkisi tek başına hileyi durdurmaz (Kır adımı).
- Host'ta test edip "gecikme yok" sanmak: host'un gecikmesi her zaman sıfır. Her zaman client tarafından da dene.

## Önceki / Sonraki
[← 2.5 – NetworkList: Skor Tablosu](../../../Module02_ConnectionSession/2_5_NetworkList_Scoreboard/Docs/README.tr.md) · Sonraki: [3.2 – Gecikme ve tahmin →](../../3_2_Latency_Prediction/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
