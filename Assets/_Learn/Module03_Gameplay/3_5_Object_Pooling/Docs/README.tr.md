# 3.5 – Object Pooling (çok sayıda mermi)

> **Modül 3 – Oynanış** · Sahne: `Scenes/3_5_Object_Pooling.unity` · Scriptler: `Scripts/BulletPool.cs`, `Scripts/Bullet.cs`, `Scripts/ShooterPlayer.cs` · Prefablar: `Prefabs/Bullet.prefab`, `Prefabs/ShooterPlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
1.7'de spawn ve despawn'ı öğrendik: spawn = `Instantiate` (yeni nesne yarat), despawn = `Destroy` (yok et). Saniyede 15 mermi atan 4 oyuncu, saniyede 60 yaratma ve 60 yok etme demek. Her biri biraz zaman alır ve çöp (garbage) bırakır. Çöp birikince Unity temizlik yapar, oyun bir anlığına **takılır**.

**Havuz (pool)** fikri basit: mermiyi yok etme, **kapat ve sakla**. Yeni mermi lazım olunca sakladığından birini **aç** ve kullan.

NGO'da bunun yolu `INetworkPrefabInstanceHandler`: NGO'ya "bu prefab'ı sen yaratma, bana sor" demek.

## Başlamadan önce
- [1.7 – Spawn ve Despawn](../../../Module01_NGOBasics/1_7_Spawn_Despawn/Docs/README.tr.md): `Spawn`, `Despawn`, prefab listesi.
- [3.1 – Sunucu Yetkili Hareket](../../3_1_Server_Authoritative_Movement/Docs/README.tr.md): client'tan gelene aynen güvenme.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Havuz (pool)** | Kapatılmış, hazır bekleyen nesnelerin listesi. Bizde bir `Stack`. |
| **Ön hazırlık (prewarm)** | Oyun başlarken havuza 20 mermi koymak. Oyun sırasında hiç `Instantiate` yapmamak için. |
| **`INetworkPrefabInstanceHandler`** | İki metotlu arayüz: `Instantiate(...)` ve `Destroy(...)`. NGO bu prefab için yaratma ve yok etme işini bunlara bırakır. |
| **`PrefabHandler.AddHandler(prefab, handler)`** | Arayüzü NGO'ya kaydetmek. Host/Client başlamadan önce, **her bilgisayarda**. |
| **`InstantiateAndSpawn`** | Sunucu tek satırda yaratır ve spawn eder. Handler kayıtlıysa yaratma kısmı bizim `Instantiate`'imize gider. |
| **Sıfırlama** | Havuzdan gelen nesne "yeni" değil, eski bir mermi. Önceki hayatından kalan her şey (sayaç, renk, hız) sıfırlanmalı. |

### Akış
```
SUNUCU                                                   CLIENT
FireRpc geldi
InstantiateAndSpawn(Bullet)
  → NGO: handler var → BulletPool.Instantiate()
       havuzda var mı? EVET → Pop, SetActive(true)
  → Spawn ──────────── spawn mesajı (yer + yön) ───────► NGO: handler var → BulletPool.Instantiate()
                                                             kendi havuzundan Pop, SetActive(true)
Her kare: mermi ileri                                    Her kare: mermi ileri (kendisi hesaplar)
1.5 sn doldu → Despawn(true)
  → NGO: handler var → BulletPool.Destroy()
       SetActive(false), Push ─ despawn mesajı ────────► BulletPool.Destroy(): SetActive(false), Push
```
Havuz **her bilgisayarda ayrı**: herkes kendi mermilerini saklar. Ağdan giden yine sadece spawn ve despawn mesajı. Havuz ağ trafiğini değiştirmez, her bilgisayarın **kendi işini** hafifletir.

### Neden mermide NetworkTransform yok?
Mermi düz gidiyor. Spawn mesajı başlangıç yerini ve yönünü zaten taşıyor. Her bilgisayar mermiyi o yönde kendisi ilerletir. Her kare yer göndermek gereksiz trafik olurdu. Mermi başına ağdan sadece 1 spawn ve 1 despawn mesajı gidiyor.

## Nasıl çalıştırılır
1. `Scenes/3_5_Object_Pooling.unity` sahnesini aç. Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. WASD ile yürü. **[Space]**'i basılı tut: son yürüdüğün yöne saniyede 15 mermi atarsın.
3. Paneldeki "Bu bilgisayarın havuzu" sayaçları **o pencerenin** havuzu. İki pencerede ayrı sayılır.

### Deney 1: Havuz çalışıyor
- Birkaç saniye ateş et. `Uçan` en fazla ~23 civarında kalır (15/sn × 1.5 sn).
- `Instantiate (yeni yaratılan)` **0'da kalır**: bütün mermiler ön hazırlıktaki 20 mermiden ve onların tekrar kullanımından geliyor.
- `Havuzdan tekrar kullanılan` sürekli artar. Client penceresinde de aynısı olur: client'ın kendi havuzu var.
- İki oyuncu aynı anda ateş ederse havuz yetmeyebilir. O zaman `Instantiate` birkaç kez artar, havuz büyür, sonra yine 0 artışla devam eder.

### Deney 2: Ne kadar fark ediyor?
- Panelin son satırı: **Ortalama süre**. Instantiate ile havuzdan almayı karşılaştırır.
- Havuzdan almak genelde **onlarca kat** daha hızlı. Bir mermi için ikisi de küçük sayılar, ama savaşta yüzlerce mermi, patlama, efekt olur.

## Kır
### Kır 1: Havuzu kapat
1. Bir pencerede **[K]**: `Havuz: KAPALI (KIR)`. **[C]** ile sayaçları sıfırla.
2. Ateş et: `Instantiate` ve `Destroy` her mermide artar. `Havuzdan tekrar kullanılan` 0'da kalır.
3. Window > Analysis > Profiler açıksa: havuz kapalıyken `GC Alloc` (çöp) her karede görünür, açıkken neredeyse sıfır.
4. Not: [K] sadece o pencerenin havuzunu kapatır. Host'ta kapatıp client'ta açık bırakabilirsin: biri yaratıp yok eder, diğeri tekrar kullanır. İkisi de aynı oyunu görür. Havuz bir **yerel** optimizasyon, ağ bunu bilmez.
5. **[K]** ile tekrar aç.

### Kır 2: Havuzdan geleni sıfırlamayı unut (en sık hata)
1. **Host**'ta **[J]**: `Tekrar kullanılan mermiyi sıfırla: UNUTULDU (KIR)`. (Mermiyi ne zaman yok edeceğine sunucu karar verdiği için bu ayar sadece host'ta var.)
2. Havuz açıkken ateş et. İlk ~20 mermi normal uçar. Sonra mermiler **çıkar çıkmaz kaybolur**, iki pencerede de.
3. Neden: `Bullet.OnNetworkSpawn` normalde `spawnTime = Time.time` yapar. Kır açıkken havuzdan gelen mermide bunu yapmıyor. Mermi önceki hayatının `spawnTime`'ını taşıyor, sunucu "1.5 saniye çoktan geçmiş" deyip hemen despawn ediyor.
4. İlk 20 neden çalıştı? Onlar ön hazırlıktan gelen, hiç uçmamış mermiler. Sorun ancak **tekrar kullanımda** ortaya çıkıyor. Bu yüzden havuz hataları "bir süre oynayınca" çıkar.
5. **[J]** ile düzelt.

Ders: Havuzdan gelen nesne temiz bir sayfa değil. `OnNetworkSpawn`'da her şeyi sıfırla: sayaçlar, hız, renk, hasar, "çarptı mı" bayrakları...

## Kod turu
**`BulletPool.cs`** (sahnede, ağsız MonoBehaviour)
- `Start`: 20 mermi yaratır, kapatır, havuza koyar. Sonra `NetworkManager.Singleton.PrefabHandler.AddHandler(bulletPrefab, this)`.
- `Instantiate(owner, pos, rot)`: havuz açıksa ve doluysa `Pop` + `SetActive(true)`. Değilse `Object.Instantiate`. Süreyi `Stopwatch` ile ölçer.
- `Destroy(no)`: havuz açıksa `SetActive(false)` + `Push`. Değilse `Object.Destroy`.
- `OnDestroy`: `RemoveHandler`.

**`Bullet.cs`**: `OnNetworkSpawn` rengi ve `spawnTime`'ı sıfırlar. `Update`: herkes ileri gider, sunucu süre/saha kontrolü yapıp `Despawn(true)` der.

**`ShooterPlayer.cs`**: WASD, `[Space]` basılıyken `FireRpc(yön)`. Sunucu yönü normalize eder ve `NetworkObject.InstantiateAndSpawn(prefab, NetworkManager, OwnerClientId, position, rotation)` der. Bu kod havuzdan habersiz: havuzu açıp kapatmak buraya hiç dokunmuyor.

## Tuzaklar
- Handler'ı sadece sunucuda kaydetmek: client spawn mesajı alınca normal `Instantiate` yapar, client'ta havuz çalışmaz. **Her bilgisayarda** kaydet.
- Handler'ı Host/Client başladıktan sonra kaydetmek: o ana kadar gelen spawn'lar havuzu atlar.
- `Despawn(false)` demek: "yok etme" demek, handler'ın `Destroy`'u çağrılmaz, nesne sahnede açık kalır. Havuzlu nesnede `Despawn(true)` de, yok etme kararını handler versin.
- Havuzdan geleni sıfırlamamak (Kır 2).
- Havuzdaki nesneleri **açık** bırakmak: NGO, Host başlarken sahnedeki açık NetworkObject'leri bulup spawn etmeye çalışır. Havuzdakiler hep `SetActive(false)` olmalı.
- Her şeyi havuzlamak: oyuncular gibi nadiren yaratılan nesneler için gereksiz karmaşa. Havuz çok sık ve çok sayıda yaratılan şeyler içindir: mermi, efekt, hasar yazısı.

## Önceki / Sonraki
[← 3.4 – Fizik: NetworkRigidbody](../../3_4_NetworkRigidbody/Docs/README.tr.md) · Sonraki: [4.1 – Relay →](../../../Module04_UGS/4_1_Relay/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
