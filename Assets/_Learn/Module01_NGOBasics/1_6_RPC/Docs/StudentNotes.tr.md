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

## "SendTo ile metodu sunucuda mı çalıştırıyoruz, yoksa SendTo'nun gösterdiği yerde mi çalışıyor?"
**Metodun gövdesi (içindeki kod) SendTo'nun gösterdiği yerde çalışır.** Sunucu bir aracı değildir. Ancak hedef sunucuysa (`SendTo.Server`) orada çalışır.

RPC metodunu çağırmak, o kodu **çalıştırmak değil, bir mektup göndermektir**:
1. Çağıran taraf (`PulseRpc();`) gövdeyi çalıştırmaz. Sadece "bu metodu çalıştırın" diye bir mesaj paketler.
2. Mesaj SendTo'nun söylediği makinelere gider.
3. Mesaj **her hedef makinede** ayrı ayrı açılır ve gövde **orada** çalışır.

| Attribute | Gövde nerede çalışır? | 1.6'daki örnek |
|---|---|---|
| `SendTo.Server` | Sadece sunucuda | `RequestColorChangeRpc`: client sunucudan renk ister |
| `SendTo.Everyone` | Herkeste (sunucu + bütün client'lar, çağıran dahil) | `PulseRpc`: küp herkesin ekranında zıplar |
| `SendTo.Owner` | Sadece nesnenin sahibinde | – |
| `SendTo.NotMe` | Çağıran hariç herkeste | – |
| `SendTo.ClientsAndHost` | Bütün client'larda (host da dahil), dedicated server'da değil | – |
| `SendTo.SpecifiedInParams` | Çağırırken `RpcTarget` ile seçtiğin yerde | `RejectedRpc`: sadece isteyen client'ta |

**Kanıt:** Client'ta [P]'ye bas. `PulseRpc`'deki `Debug.Log` **iki pencerede de** görünür. Sunucu sadece aracı olsaydı log sadece host'ta çıkardı.

**Akılda kalacak cümle:** *"Ben çağırırım, SendTo nerede çalışacağını söyler, kod orada koşar."*

**Not:** Client-Server'da client'lar birbirine doğrudan bağlı değildir. Client'tan `SendTo.Everyone` gönderilince mesaj teknik olarak sunucunun üstünden diğer client'lara iletilir, ama bu sadece taşımadır. Gövde sunucuda bir kez, her client'ta da bir kez, **her makinede kendi kopyasında** çalışır.
