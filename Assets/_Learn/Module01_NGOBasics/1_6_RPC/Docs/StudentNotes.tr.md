# 1.6 – RPC: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## SendTo ve RpcParams: neden ikisi birden var?
- **`SendTo`:** Mesaj **nereye** gidiyor? Attribute'ta bir kez yazılır, oyun sırasında değişmez. Çoğu RPC için tek ihtiyacın budur.
- **`RpcParams`:** SendTo'nun yapamadığı iki iş için var. Bir zarf gibi düşün, iki bölmesi var:

| Bölme | Ne zaman bakılır | Kim doldurur | Ne yazar |
|---|---|---|---|
| `Receive` | **Alırken** | NGO, mesaj vardığında | **Kim** gönderdi (`SenderClientId`) |
| `Send` | **Gönderirken** | Çağıran, sadece `SendTo.SpecifiedInParams` ile | **Nereye** gitsin |

- `SenderClientId`'yi client **sahteleyemez**. NGO mesajın hangi bağlantıdan geldiğine bakarak yazar. Sunucu kontrolünün işe yaramasının sebebi bu.
- Günlük kullanımda `RpcParams`'ı neredeyse hep **alırken** kullanırsın: "kim gönderdi?" sorusu için.

## `RpcParams rpcParams = default` içindeki `default` ne?
NGO'nun bir seçeneği değil, C#'ın özelliği: "Bu parametreyi vermezsen boş değer kullan." Satır hep böyle kalır. Seçim, metodu **çağırırken** parantezin içine ne koyduğuna göre yapılır:

| Çağırırken | Ne olur | Ne zaman |
|---|---|---|
| `Rpc()` (boş) | Hedefi `SendTo` belirler | Neredeyse her zaman |
| `Rpc(RpcTarget.Single(id, RpcTargetUse.Temp))` | Sadece bir client'a | Hedef oyun sırasında belli oluyorsa (`SpecifiedInParams` gerekir) |
| `Rpc(RpcTarget.Group(...))` / `RpcTarget.Not(...)` | Birkaç client'a / biri hariç herkese | Aynı şekilde |
| `Rpc(LocalDeferMode.Defer)` | Kendi makinende bir sonraki tick'te çalış | İleri seviye, nadir |

Bu derste `RejectedRpc`, "hedef oyun sırasında belli oluyor" durumunun örneği: reddedilme mesajı sadece hileyi deneyen client'a gidiyor.
