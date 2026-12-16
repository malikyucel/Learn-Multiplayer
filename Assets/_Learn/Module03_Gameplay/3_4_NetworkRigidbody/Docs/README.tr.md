# 3.4 – Fizik: NetworkRigidbody

> **Modül 3 – Oynanış** · Sahne: `Scenes/3_4_NetworkRigidbody.unity` · Scriptler: `Scripts/PhysicsPlayer.cs`, `Scripts/NetBall.cs`, `Scripts/LocalBall.cs` · Prefablar: `Prefabs/PhysicsPlayer.prefab`, `Prefabs/NetBall.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
3.3 notlarında gördük: animasyonun sonucu her bilgisayarda aynı çıkar, fiziğin sonucu çıkmaz. Küçük ondalık farklar, çarpışmaların sırası... İki bilgisayar aynı topu aynı şekilde itse bile bir süre sonra top farklı yerlerde olur.

Çözüm: fiziği **tek bir bilgisayar** hesaplar, diğerleri sadece **sonucu** (yeri) alır. `NetworkRigidbody` bunu ayarlayan bileşen:
- Yetkisi olan bilgisayarda (burada sunucu) Rigidbody normal çalışır: yerçekimi, çarpışma, kuvvet.
- Diğerlerinde Rigidbody **kinematik** yapılır: fizik kapalı, yer NetworkTransform'dan gelir.

## Başlamadan önce
- [1.4 – Sahiplik ve Oyuncu Hareketi](../../../Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.tr.md): NetworkTransform.
- [3.1 – Sunucu Yetkili Hareket](../../3_1_Server_Authoritative_Movement/Docs/README.tr.md): Server yetkisi, girdiyi RPC ile gönder.
- [3.3 notları](../../3_3_NetworkAnimator/Docs/StudentNotes.tr.md): "Sebebi mi gönder, sonucu mu?"
- Unity Rigidbody temeli: `AddForce`, `isKinematic`, `FixedUpdate`.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Rigidbody** | Unity'nin fizik bileşeni. Yerçekimi, çarpışma, kuvvet. |
| **Kinematik** (`isKinematic`) | Fizik bu gövdeyi itemez, kuvvet işlemez. Ama kod onu taşıyabilir ve o başkalarını iter (buldozer gibi). |
| **NetworkRigidbody** | NetworkTransform + Rigidbody'nin yanına konur. Yetkisi olanda fizik açık, diğerlerinde kinematik. |
| **Auto Update Kinematic State** | NetworkRigidbody'nin bu ayarı açıksa kinematikliği o seçer. Oyuncuda **kapalı**: oyuncu her yerde kinematik kalsın diye. |
| **Use Rigid Body For Motion** | NetworkTransform yeri Rigidbody üzerinden uygulasın (`MovePosition`). Böylece kinematik oyuncu topları düzgün iter. |
| **Ağsız top** | Gri top. NetworkObject yok, her bilgisayar kendisi hesaplıyor. Kır adımı için. |

### Kim neyi hesaplıyor?
```
                     HOST (sunucu)                    CLIENT
Sarı toplar          fizik AÇIK, hesaplar             kinematik, yeri ağdan gelir
Oyuncular            kinematik, yeri sahibinden       kinematik, yeri sahibinden
Gri top (ağsız)      kendi hesaplar                   kendi hesaplar   ← iki ayrı dünya!

Client [Space]:  KickRpc ──► Sunucu: yakındaki sarı toplara AddForce ──► yeni yerler NetworkTransform ile herkese
```

## Nasıl çalıştırılır
1. `Scenes/3_4_NetworkRigidbody.unity` sahnesini aç. Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. Sahada 5 sarı top (ağdaki toplar) ve 1 gri top (ağsız) var.
3. Panelde: "Bu pencerede ağdaki topların fiziği": host'ta **BURADA hesaplanıyor**, client'ta **kapalı (kinematik)**.

### Deney 1: Topları it
- Herhangi bir pencerede yürüyüp sarı toplara çarp: toplar itilir, duvarlardan seker.
- Diğer pencerede de toplar **aynı yerlere** gider. Çünkü fiziği sadece sunucu hesaplıyor.
- Client'ta kendi oyuncunla it: top çok kısa bir gecikmeyle kıpırdar. Client'taki top kinematik: seni sunucu iter, sen sonucu görürsün.

### Deney 2: Tekme (RPC)
- Sarı topların yanında **[Space]**: yakındaki toplar uçar.
- Client'ta panel: `Gönderilen tekme` ve `sunucu uyguladı` artar, `Sunucu 2 topa tekme uyguladı` gibi bir yazı çıkar.
- Akış 3.1 ile aynı: client "tekmeledim" der, kuvveti sunucu uygular. Sunucu tekmenin yerini client'tan almaz, oyuncunun **kendi bildiği** yerine bakar.
- **[R]**: ağdaki topları başlangıç yerine koyar (herkeste).

## Kır
### Kır 1: Ağsız top (her bilgisayar kendisi hesaplasın)
1. Gri topa yürüyüp çarp ya da yanında **[Space]** bas.
2. İki pencereyi karşılaştır: gri topun üstünde `AĞSIZ (x, z)` yazar. Değerler **farklı**.
3. Tekme en net örnek: tekmeyi atan pencerede gri top uçar, diğer pencerede **yerinde durur**. Tekme kodu sadece o bilgisayarda çalıştı.
4. Sadece itmek bile farkı yaratır: diğer oyuncu senin ekranında biraz geriden gelir (interpolation), gri topa farklı anda ve yerde çarpar. Fark büyür, kapanmaz.
5. **[T]** gri topu sadece o pencerede sıfırlar. İki pencerede de bas, sonra tekrar dene.

### Kır 2: Tekmeyi RPC'siz, kendi bilgisayarında uygula
1. **Client**'ta **[K]**: `Tekme: YEREL, RPC yok (KIR)`.
2. Sarı topların yanında **[Space]**: hiçbiri kıpırdamaz. Console: `[3.4] Yerel tekme: ... Client'ta toplar kinematik: kıpırdamazlar.`
3. Neden: client'ta sarı toplar kinematik, `AddForce` kinematik gövdeye işlemez. NetworkRigidbody client'ın topları kendi başına oynatmasını zaten engelliyor.
4. Aynısını **host**'ta dene: host'ta toplar uçar ve client'ta da görünür. Host sunucu, toplar onda kinematik değil. Yani "yerel" tekme sadece yetkili bilgisayarda işe yarar.
5. **[K]** ile tekrar RPC'ye dön.

Ders: Fizikte tek bir hakem olmalı. Herkes kendi hesaplarsa (gri top) dünyalar ayrılır. Hakem olmayan bilgisayar ancak hakeme **sorar** (RPC).

## Kod turu
**`PhysicsPlayer.cs`** (oyuncu)
- `OnNetworkSpawn`: Rigidbody'yi her yerde kinematik yapar.
- `FixedUpdate` (sahibi): `body.MovePosition` ile yürür. Fizik adımında ve `MovePosition` ile giden kinematik gövde çarptıklarını düzgün iter.
- `Kick`: gri topu her zaman **yerel** iter. [K] kapalıysa `KickRpc` gönderir, açıksa sarı toplara da yerel `AddForce` dener.
- `KickRpc` (sunucu): oyuncunun sunucudaki yerine bakar, yakındaki `NetBall`'lara itiş uygular, `ReportKickRpc` ile sahibine sonucu söyler.
- `ResetBallsRpc` ([R]): sunucu topları sıfırlar.

**`NetBall.cs`** (sarı top): sahnede hazır duran (in-scene placed) NetworkObject. `All` listesi, `SimulatesHere` (= `!isKinematic`), `ServerReset` (`NetworkRigidbody.SetPosition` / `SetLinearVelocity`).

**`LocalBall.cs`** (gri top): sıradan Rigidbody. Ağla ilgili hiçbir şeyi yok.

**Prefablar**
- `PhysicsPlayer`: NetworkTransform (**Owner**), Rigidbody (kinematik, yerçekimi yok), NetworkRigidbody (Use Rigid Body For Motion **açık**, Auto Update Kinematic State **kapalı**), BoxCollider.
- `NetBall`: NetworkTransform (**Server**, ölçek senkronu kapalı), Rigidbody, NetworkRigidbody (Use Rigid Body For Motion **açık**), SphereCollider.

## Tuzaklar
- NetworkRigidbody koymadan Rigidbody + NetworkTransform kullanmak: client'ta da fizik çalışır, NetworkTransform da yeri yazar. İkisi kavga eder, top titrer ya da düşer.
- Client'ta topa `AddForce` deyip çalışmasını beklemek: client'ta top kinematik (Kır 2). Kuvveti sunucuya RPC ile iste.
- Oyuncuya NetworkRigidbody koyup Auto Update Kinematic State'i açık bırakmak: sahibinde fizik açılır, toplar oyuncuyu itip devirir.
- Oyuncuyu `transform.position` ile taşımak: kinematik gövde ışınlanır, toplara hız vermez, itmeler sert olur. `FixedUpdate` + `MovePosition` kullan.
- Client'ın kendi ittiği top kısa bir gecikmeyle hareket eder: sunucu itip sonucu geri yolluyor. Hızlı oyunlarda bunun için de tahmin gerekir (3.2), fizikte bu çok daha zor.
- Çok sayıda fizik nesnesi = çok sayıda NetworkTransform güncellemesi. Duran toplar güncelleme göndermez, ama hepsi hareket ederse trafik artar.

## Önceki / Sonraki
[← 3.3 – NetworkAnimator](../../3_3_NetworkAnimator/Docs/README.tr.md) · Sonraki: [3.5 – Object pooling →](../../3_5_Object_Pooling/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
