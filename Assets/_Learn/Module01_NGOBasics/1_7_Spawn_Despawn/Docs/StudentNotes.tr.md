# 1.7 – Spawn ve Despawn: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## Spawn kodu `[Rpc(SendTo.Server)]` içinde olsaydı?
Tahminim "sadece sunucuda oluşur" idi. **Yanlış:** Gövde sunucuda çalışır, sunucunun Spawn yetkisi var, top **herkeste** görünür. `RequestBallRpc` ile aynı sonuç.

**Kural:** `Instantiate` "bende oluştur" der, `Spawn` "herkese duyur" der. Bir şeyin herkeste görünmesi için sunucunun ikisini de yapması gerekir.

| Nerede çalışıyor | Ne yapıyor | Sonuç |
|---|---|---|
| Sunucu | `Instantiate` + `Spawn` | **Herkeste** görünür |
| Sunucu | Sadece `Instantiate` | **Sadece host'ta** görünür |
| Client | `Instantiate` + `Spawn` | Spawn reddedilir, **sadece client'ta** hayalet kalır |
| `SendTo.Everyone` RPC'si | `Instantiate` + `Spawn` | Host'ta 1 top. Client'ta ağdan gelen top **artı** kendi hayaleti, yani 2 top |

## Spawn ile SpawnWithOwnership arasındaki fark
İkisi de nesneyi herkeste oluşturur. Tek fark **sahibinin kim olduğu**:
- `Spawn()`: Sahibi sunucu (0). Host'ta [G] ile oluşan mavi top.
- `SpawnWithOwnership(1)`: Sahibi client 1. Client'ın [B] ile istediği turuncu top.

RPC ile ilgisi yok. RPC sadece "kod hangi makinede çalışsın?" sorusunun cevabı. Bu derste iki adım ayrı:
1. **RPC:** Client sunucuya "top istiyorum" der.
2. **Spawn:** Sunucu topu herkese oluşturur.

## `RequestBallRpc` zaten sunucuda çalışıyor, `if (sender != OwnerClientId)` neden var?
Kontrol **sunucuda** çalışıyor. Sorusu "ben client miyim?" değil, şu: **"İsteği gönderen, bu küpün sahibi mi?"** RPC'nin varsayılan izni Everyone olduğu için, bir client başkasının küpünde de RPC çağırabilir (1.6'daki [X] hilesi).

## `OwnerClientId` sunucuda nasıl "bu küpün sahibi" anlamına geliyor?
`OwnerClientId` **makineye değil, nesneye** ait. Sunucuda her oyuncunun bir küp kopyası var ve her kopya kendi sahibini biliyor. RPC hep **belirli bir küp üzerinde** çalışır. Client 1 kendi küpünde çağırınca, sunucu metodu kendi makinesindeki **client 1'in küpünde** çalıştırır.

Metodun içindeki iki ID farklı yerden gelir:

| Değer | Nereden gelir | Anlamı |
|---|---|---|
| `sender` | NGO mesajla birlikte getirir | İsteği kim gönderdi |
| `OwnerClientId` | Sunucudaki küp kopyasının kendi bilgisi | Küpün sahibi |

- Kendi küpünde çağırınca ikisi de senin ID'in, istek geçer.
- Başkasının küpünde çağırınca farklı olurlar, istek reddedilir.

| Soru | Neye bakarsın | Kime ait |
|---|---|---|
| "Kod hangi makinede çalışıyor?" | `IsServer`, `IsClient`, `NetworkManager.LocalClientId` | Makine |
| "Bu küpün sahibi kim?" | `OwnerClientId`, `IsOwner` | Nesne |
