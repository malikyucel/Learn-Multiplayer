# 1.7 – Spawn ve Despawn (Oyun Çalışırken Nesne Yaratmak)

> **Modül 1 – NGO Temelleri** · Sahne: `Scenes/1_7_Spawn_Despawn.unity` · Scriptler: `Scripts/SpawnerPlayer.cs`, `Scripts/NetBall.cs` · Prefab'lar: `Prefabs/SpawnerPlayer.prefab`, `Prefabs/NetBall.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Şimdiye kadar ağdaki tek nesne oyuncunun kendisiydi ve onu NGO otomatik spawn ediyordu. Gerçek oyunda mermi, top, eşya gibi şeyleri **oyun çalışırken** yaratır ve yok edersin. Bu derste sunucunun nesne **spawn** etmesini, **despawn** etmesini ve client'ın neden bunu kendisi yapamadığını öğreneceksin.

## Başlamadan önce
- [1.3 – NetworkObject ve Yaşam Döngüsü](../../1_3_NetworkObject_Lifecycle/Docs/README.tr.md): spawn, `OnNetworkSpawn` / `OnNetworkDespawn`.
- [1.6 – RPC](../../1_6_RPC/Docs/README.tr.md): client sunucudan bir şey ister.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Instantiate** | Unity'nin normal kopyalama komutu. Nesne **sadece o makinede** oluşur, ağdan haberi yok. |
| **Spawn()** | Instantiate edilmiş NetworkObject'i ağa kaydeder. Artık **her client kendi kopyasını** oluşturur. Sahibi sunucudur. |
| **SpawnWithOwnership(clientId)** | Aynısı, ama sahibi verdiğin client olur. |
| **Despawn()** | Nesneyi ağdan çıkarır. Varsayılan olarak her makinedeki kopyayı da **yok eder**. |
| **Sadece sunucu** | Spawn ve Despawn'ı **sadece sunucu** yapabilir. Client yapmak isterse RPC ile ister (1.6). |
| **Network Prefabs listesi** | Spawn edilecek her prefab `DefaultNetworkPrefabs` listesinde olmalı. Client, sunucu "şu prefab'dan bir tane oluştur" dediğinde neyi kopyalayacağını bu listeden bulur. |

### Akış: client top istiyor
```
Client: [B] → RequestBallRpc()
        ↓ RPC
Sunucu: Instantiate(ballPrefab)        → top sadece sunucuda var
        ball.SpawnWithOwnership(1)     → "herkes bu topu oluştursun"
        ↓ ağ
Herkes: kendi kopyasını oluşturur → OnNetworkSpawn
        ... 3 saniye ...
Sunucu: ball.Despawn()
        ↓ ağ
Herkes: OnNetworkDespawn → kopya yok edilir
```

## Nasıl çalıştırılır
1. Sahneyi aç ve Play'e bas.
2. Editörde **Host**'a, virtual player'da **Client**'a bas.
3. Aşağıdaki deneyleri yap. Sağ üstteki panel o penceredeki top sayısını gösterir.

### Deney 1: Top iste
**Client penceresinde [B]'ye bas.** Turuncu bir top (client'ın rengi) iki ekranda da ileri uçar, 3 saniye sonra iki ekranda da kaybolur. İki Console'da da `spawn oldu` ve `despawn oldu` logları çıkar. Host'un Console'unda ayrıca `[1.7 Sunucu] client 1 için top spawn edildi` yazar.

Host'ta da [B]'ye bas: mavi top. Birkaç kez hızlı bas: panelde "ağda" sayısı iki pencerede **aynı** artıp azalır.

### Deney 2: Hareketi kim yapıyor?
Topun `Update`'i sadece **sunucuda** hareket ettirir. Client'ta top, NetworkTransform (Authority = Server) sayesinde hareket eder. Top client'ın sahipliğinde olsa bile hareket yetkisi sunucuda. **Sahiplik ile yetki ayrı ayarlar** (1.4'teki gibi).

## Kır
**Client penceresinde [G]'ye bas.** Client topu kendisi `Instantiate` edip `Spawn()` çağırır.

- Client'ın Console'unda NGO'nun hatası: `Only server can spawn NetworkObjects.`
- Client ekranında **koyu gri** bir top uçar. Panelde "hayalet 1" yazar.
- **Host penceresine bak:** orada hiçbir şey yok. Bu top ağa hiç kaydedilmedi, sadece client'ın makinesinde yaşıyor.

Şimdi **host penceresinde [G]'ye bas.** Bu sefer çalışır: top iki ekranda da görünür (mavi, sahibi sunucu). Host sunucu olduğu için Spawn yetkisi var. Aynı kod, farklı makinede farklı sonuç.

Ders: **Ağda bir şey yaratmak sunucunun işi.** Client sadece ister.

## Kod turu
**`SpawnerPlayer.cs`** (oyuncu küpü)
- `ballPrefab`: Inspector'da `NetBall` prefab'ı atanmış. Tipi `NetworkObject`, böylece `Instantiate` direkt `NetworkObject` döner.
- `RequestBallRpc` (`SendTo.Server`): gönderen kontrolü (1.6), `Instantiate`, `SpawnWithOwnership(sender)`.
- `SpawnGhostBall`: kır adımı. `Instantiate` + `Spawn()`, sonra `IsSpawned` ile tuttu mu diye bakar.
- `OnGUI`: sahnedeki `NetBall`'ları sayar: `IsSpawned` olanlar "ağda", olmayanlar "hayalet".

**`NetBall.cs`** (top)
- `OnNetworkSpawn`: sahibine göre renk. Her makinede çalışır.
- `Start`: spawn edilmemişse "hayalet" olarak koyu griye boyar.
- `Update`: hareket ve ömür sayacı **sadece sunucuda** (ve hayalette). Süre dolunca sunucu `NetworkObject.Despawn()`, hayalet `Destroy()`.
- `OnNetworkDespawn`: despawn'ın her makineye ulaştığını loglar.

**Prefab'lar:** `NetBall` = Sphere + `NetworkObject` + `NetworkTransform` (**Server**) + `NetBall`. `SpawnerPlayer` = Cube + `NetworkObject` + `NetworkTransform` (Owner) + `SpawnerPlayer`.

## Tuzaklar
- Client'ta `Spawn()` çağırmak: hata, nesne sadece sende kalır. Sunucudan RPC ile iste.
- Spawn edilecek prefab'ı Network Prefabs listesine eklememek: client nesneyi oluşturamaz.
- Spawn'dan önce ayarlanması gereken şeyleri (pozisyon, başlangıç değerleri) Spawn'dan **sonra** ayarlamak. Pozisyonu `Instantiate`'te ver.
- Client'ta `Destroy()` ile ağ nesnesi silmek. Silme (despawn) sunucunun işi.
- Çok sık spawn/despawn: her biri ağ mesajı. Mermi gibi çok sayıdaki şey için ileride **object pooling** kullanılır.

## Önceki / Sonraki
[← 1.6 – RPC](../../1_6_RPC/Docs/README.tr.md) · Sonraki: [1.8 – Sahiplik Değiştirme →](../../1_8_Ownership_Change/Docs/README.tr.md)
