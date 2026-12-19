# 1.8 – Sahiplik Değiştirme (Eşya Alıp Bırakmak)

> **Modül 1 – NGO Temelleri** · Sahne: `Scenes/1_8_Ownership_Change.unity` · Scriptler: `Scripts/PickupPlayer.cs`, `Scripts/Crate.cs` · Prefab'lar: `Prefabs/PickupPlayer.prefab`, `Prefabs/Crate.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Şimdiye kadar bir nesnenin sahibi spawn anında belirleniyordu ve hep öyle kalıyordu. Oyunlarda ise eşyalar el değiştirir: yerden bir kutu alırsın, bırakırsın, başkası alır. Bu derste sunucunun **oyun sırasında sahipliği değiştirmesini** ve yeni sahibin nesneyi kontrol etmeye başlamasını öğreneceksin.

## Başlamadan önce
- [1.4 – Sahiplik Bayrakları](../../1_4_Ownership_PlayerMovement/Docs/README.tr.md): `IsOwner`, NetworkTransform (Owner).
- [1.5 – NetworkVariable](../../1_5_NetworkVariable/Docs/README.tr.md) ve [1.6 – RPC](../../1_6_RPC/Docs/README.tr.md).

## Temel fikirler
| Terim                              | Tek cümleyle                                                                                                                               |
| ---------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| **ChangeOwnership(clientId)**      | Nesnenin sahibini değiştirir. **Sadece sunucu** çağırabilir.                                                                               |
| **RemoveOwnership()**              | Sahipliği sunucuya geri verir. Yine sadece sunucu.                                                                                         |
| **OnGainedOwnership()**            | Sadece **yeni sahibin** makinesinde çalışır: "bu artık benim".                                                                             |
| **OnLostOwnership()**              | Sadece **eski sahibin** makinesinde çalışır: "bu artık benim değil".                                                                       |
| **OnOwnershipChanged(eski, yeni)** | **Herkeste** çalışır: sahip değişti.                                                                                                       |
| **NetworkObjectReference**         | Bir ağ nesnesini RPC ile göndermenin yolu. Nesnenin kendisi değil, "hangi nesne" bilgisi gider. Sunucu `TryGet` ile kendi kopyasını bulur. |
| **In-scene placed**                | Sahneye önceden konmuş NetworkObject. Sunucu başlayınca kendiliğinden spawn olur, sahibi sunucudur. Bu dersteki kutular böyle.             |

### Akış: client kutu alıyor
```
Client 1: [E] → en yakın kutuyu bul → RequestPickupRpc(kutu)
          ↓ RPC (NetworkObjectReference)
Sunucu:   TryGet → kutu bulundu
          kontrol: kutu boşta mı? oyuncu yakın mı?
          kutu.ChangeOwnership(1)      → sahibi artık 1
          held.Value = true            → herkese "kutu elde"
          ↓ ağ
Client 1: OnGainedOwnership → artık IsOwner = true
          Update: kutuyu oyuncunun üstüne taşı
          NetworkTransform (Owner) → pozisyonu herkese yayar
```
Kilit nokta: kutunun NetworkTransform'u **Owner** modunda. Sahiplik değişince **pozisyonu yazma yetkisi de** yeni sahibe geçer. Bu yüzden client kutuyu taşıyabiliyor.

## Nasıl çalıştırılır
1. Sahneyi aç ve Play'e bas.
2. Editörde **Host**'a, virtual player'da **Client**'a bas.
3. Ortada üç kahverengi kutu var. Hepsinin sahibi sunucu (0).

### Deney 1: Kutu al ve taşı
**Client penceresinde** WASD ile bir kutuya yaklaş, **[E]**'ye bas. Kutu turuncu olur (client'ın rengi), oyuncunun üstüne çıkar ve onunla birlikte hareket eder. **Host penceresinde de** aynısını görürsün. Etiket "Sahibi: 1" yazar.

Console'lara bak:
- **Client:** `sahipliği KAZANDIM` (OnGainedOwnership) ve `sahip 0 → 1` (OnOwnershipChanged).
- **Host:** `sahip 0 → 1` ve `[1.8 Sunucu] client 1 aldı`.

### Deney 2: Bırak
Client'ta **[Q]**'ya bas. Kutu yere iner, tekrar kahverengi olur, sahibi 0'a döner. Client Console'unda `sahipliği KAYBETTİM` yazar.

### Deney 3: Elde olanı almaya çalış
Client bir kutuyu tutarken host'u o kutuya yaklaştır ve host'ta **[E]**'ye bas. Kutu değişmez. Host'un Console'unda `zaten 1'in elinde` uyarısı çıkar. Sunucu `held` değişkenine bakıp isteği reddetti.

### Deney 4: Sahibi oyundan çıkarsa?
Client bir kutuyu tutarken client'ta **Shutdown**'a bas. Kutu host'ta yerinde kalır, kahverengi olur, sahibi 0'a döner. Kutunun NetworkObject'inde **Dont Destroy With Owner** açık. Kapalı olsaydı kutu, sahibiyle birlikte **yok olurdu**.

## Kır
**Client penceresinde** bir kutuya yaklaş ve **[F]**'ye bas. Client, `ChangeOwnership`'i doğrudan kendisi çağırır.

- Client'ın Console'unda NGO'nun hatası: `Only the server can change ownership! (ignoring)`
- Kutu kahverengi kalır, etikette hâlâ "Sahibi: 0" yazar. Hiçbir şey değişmedi.

Ders: Spawn gibi (1.7), sahiplik değiştirmek de **sunucunun işi**. Client sadece RPC ile ister ([E]).

## Kod turu
**`PickupPlayer.cs`** (oyuncu)
- `Update`: WASD hareketi. [E] en yakın kutuyu bulup `RequestPickupRpc(crate.NetworkObject)` çağırır. `NetworkObject` otomatik olarak `NetworkObjectReference`'a çevrilir. [Q] elindeki kutu için `RequestDropRpc`. [F] kır adımı.
- `RequestPickupRpc` / `RequestDropRpc` (`SendTo.Server`): gönderen kontrolü (1.6), `crateRef.TryGet(...)` ile kutuyu bulur, işi kutuya devreder.

**`Crate.cs`** (kutu)
- `held`: NetworkVariable\<bool\>, sadece sunucu yazar. Kutunun elde olup olmadığı.
- `ServerTryPickup`: boşta mı ve yakın mı diye kontrol eder, sonra `ChangeOwnership` + `held = true`.
- `ServerTryDrop`: elindeki kişi mi diye kontrol eder, sonra `held = false` + `RemoveOwnership` + yere indirir.
- `OnGainedOwnership` / `OnLostOwnership` / `OnOwnershipChanged`: logları basar ve rengi günceller. Sahibi çıkınca `held`'i sıfırlar.
- `Update`: **sahibi benim ve elimde** ise oyuncumun üstünde dur.

**Prefab'lar:** `Crate` = Cube + `NetworkObject` (**Dont Destroy With Owner** açık) + `NetworkTransform` (**Owner**) + `Crate`. Sahnede üç tane var. `PickupPlayer` = Cube + `NetworkObject` + `NetworkTransform` (Owner) + `PickupPlayer`.

## Tuzaklar
- `ChangeOwnership`'i client'ta çağırmak: hata, değişiklik olmaz.
- Kutunun NetworkTransform'u **Server** modunda olsaydı: sahiplik değişse bile client kutuyu taşıyamazdı (1.4'teki her karede ezme).
- Sunucuda "kutu boşta mı?" kontrolü yapmamak: iki oyuncu aynı kutuyu birbirinden çalabilir.
- **Dont Destroy With Owner** kapalıyken, sahibi çıkınca nesne de yok olur. Eşyalar için genelde açık olmalı.
- Sahipliği çok sık değiştirmek: her değişiklik bir ağ mesajı ve gecikme sırasında kısa süre iki taraf da yetkili sanabilir.
- RPC'ye `GameObject` ya da `Crate` göndermeye çalışmak. Ağ nesnesi göndermek için `NetworkObjectReference` kullan.

## Önceki / Sonraki
[← 1.7 – Spawn ve Despawn](../../1_7_Spawn_Despawn/Docs/README.tr.md) · Sonraki: [2.1 – Connection Approval →](../../../Module02_ConnectionSession/2_1_Connection_Approval/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
