# 1.8 – Sahiplik Değiştirme: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## Dersin özeti (kendi cümlelerimle)
Sahipliği değiştiren metotları **kutuya** yazdık. Bunları **oyuncunun** içinden çağırdık, ve **RPC ile sunucuda** çalıştırdık.

1. **Kutu (`Crate`):** Sahipliği değiştiren metotlar (`ServerTryPickup`, `ServerTryDrop`) ve kontroller ("boşta mı?", "yakın mı?").
2. **Oyuncu (`PickupPlayer`):** [E]'ye basınca hangi kutunun istendiğini `NetworkObjectReference` ile RPC'ye koyar.
3. **RPC sunucuda çalışır:** Gönderen kontrolünden sonra kutunun metodunu çağırır, kutu da `ChangeOwnership` yapar.

## Eksik iki parça
- **RPC neden oyuncuda, kutuda değil?** Sunucu `sender == OwnerClientId` ile "isteği bu oyuncunun sahibi mi gönderdi?" diye bakıyor. Mesafeyi de sunucunun bildiği oyuncu pozisyonuyla ölçüyor. Yani **oyuncu "kim istiyor?"**, **kutu "verilebilir mi?"** sorusunu cevaplıyor.
- **Sahiplik değişince ne oluyor?** Yeni sahibin makinesinde `IsOwner` true olur ve kutu oyuncuyu takip eder. NetworkTransform Owner modunda olduğu için pozisyonu artık yeni sahip yazar. Yani sahipliği değiştirmek **kontrolü devretmek** demek.
