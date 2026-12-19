# 1.3 – NetworkObject, NetworkBehaviour ve Yaşam Döngüsü

> **Modül 1 – NGO Temelleri** · Sahne: `Scenes/1_3_NetworkObject_Lifecycle.unity` · Script: `Scripts/LifecycleLogger.cs` · Prefab: `Prefabs/LifecyclePlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Bir GameObject'i **ağ nesnesi** yapan şeyin ne olduğunu ve ağ bilgilerinin (sahip, sunucu/client) yaşam döngüsünün **hangi anında** geçerli hâle geldiğini anlamak.

## Başlamadan önce
- [1.1 – NetworkManager ve Başlatma Modları](../../1_1_NetworkManager_StartModes/Docs/README.tr.md): Host/Client başlatma, client id'ler, bağlantı olayları.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **NetworkObject** | Nesnenin ağdaki kimlik kartı. Bu bileşen olmadan nesne sadece senin makinende yaşar. `NetworkObjectId` her makinede aynıdır, yani "17 numaralı nesne" herkes için aynı nesnedir. |
| **NetworkBehaviour** | Ağdan haberi olan `MonoBehaviour`: `IsServer`, `IsOwner`, `OwnerClientId`, ileride de RPC'ler ve NetworkVariable'lar. Aynı objede ya da bir üst objede NetworkObject ister. |
| **Spawn** | NetworkObject'i ağa kaydetmek. Sunucu spawn eder, her client kendi kopyasını oluşturur. |
| **OnNetworkSpawn()** | Ağ dünyasının `Start()` metodu: nesne artık ağ kimliğine sahip. Ağ bayrakları **ancak bu noktadan sonra güvenilirdir**. |
| **OnNetworkDespawn()** | Nesne ağdan çıkarıldı (genelde ardından `OnDestroy` gelir). |
| **Player prefab** | `NetworkManager → Player Prefab`: her bağlanan client için otomatik olarak bir kopya spawn edilir ve sahibi o client olur. |

### Yaşam döngüsü sırası
```
Awake  →  OnNetworkSpawn  →  Start   …   OnNetworkDespawn  →  OnDestroy
          (ağ bayrakları geçerli)
```
Dinamik olarak spawn edilen nesnelerde (player prefab gibi) `OnNetworkSpawn`, `Start`'tan **önce** ve `Awake` ile aynı karede çalışır.

### Her makinede her oyuncunun bir kopyası var
Bir host ve bir client olduğunda **iki** makinede de **ikişer** `LifecyclePlayer` bulunur (sahibi 0 olan ve sahibi 1 olan). Her makinede bunlardan yalnızca birinde `IsOwner` true olur.

## Nasıl çalıştırılır
1. Sahneyi aç ve Play'e bas.
2. Editörde **Host**'a, virtual player'da (Multiplayer Play Mode) **Client**'a bas.
3. Önce client'ı, sonra host'u kapat. İki taraftaki `[1.3 …]` loglarını karşılaştır.

## Kod turu (`LifecycleLogger.cs`)
- `Awake` ve `Start` normal Unity mesajlarıdır. `OnNetworkSpawn` ve `OnNetworkDespawn` ise `NetworkBehaviour`'dan gelen **override** metotlardır.
- `Log()` önce `IsSpawned` değerini kontrol eder: spawn olmadan önce `IsServer` ve `IsOwner` anlamlı değildir, bu yüzden `not spawned` yazar.
- `OnDestroy()` override edilmiş ve içinde `base.OnDestroy()` çağrılıyor.

## Tuzaklar
- `IsOwner`, `IsServer` ya da `OwnerClientId` değerlerini `Awake` veya `Start` içinde okumak: yanlış ya da varsayılan değer alırsın. Ağla ilgili kurulum kodunu `OnNetworkSpawn` içine yaz.
- `OnDestroy`'u override edip `base.OnDestroy()` çağrısını unutmak: NGO'nun kendi temizliği atlanır.
- Sahnede yanlışlıkla bir NetworkObject kopyası bırakmak: bu nesne *sahneye yerleştirilmiş (in-scene placed)* sayılır ve kendiliğinden spawn olur (sahibi sunucu).
- Üstünde `NetworkObject` olmayan bir `NetworkBehaviour` ağda hiçbir şey yapmaz.

## Önceki / Sonraki
[← 1.1 – NetworkManager ve Başlatma Modları](../../1_1_NetworkManager_StartModes/Docs/README.tr.md) · Sonraki: [1.4 – Sahiplik Bayrakları ve Oyuncu Hareketi →](../../1_4_Ownership_PlayerMovement/Docs/README.tr.md)
