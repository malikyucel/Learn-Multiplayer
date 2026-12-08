# 1.6 – RPC (Remote Procedure Call)

> **Modül 1 – NGO Temelleri** · Sahne: `Scenes/1_6_RPC.unity` · Scriptler: `Scripts/RpcPlayer.cs`, `Scripts/RpcLessonPanel.cs` · Prefab: `Prefabs/RpcPlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
1.5'te client, sunucunun değişkenine (`colorIndex`) yazamadı: "Yazma izni yok". Doğru yol, sunucudan **istemek**. Bu derste **RPC** ile başka bir makinede metot çalıştırmayı, sunucunun isteği **kontrol etmesini** ve RPC ile NetworkVariable arasındaki farkı öğreneceksin.

## Başlamadan önce
- [1.5 – NetworkVariable](../../1_5_NetworkVariable/Docs/README.tr.md): yazma izinleri, `OnValueChanged`, sonradan bağlanma.

## Temel fikirler
| Terim                        | Tek cümleyle                                                                                                  |
| ---------------------------- | ------------------------------------------------------------------------------------------------------------- |
| **RPC**                      | "Bu metodu **orada** çalıştır" mesajı. Sen çağırırsın, gövde hedef makinede çalışır.                          |
| **`[Rpc(SendTo.X)]`**        | Metodun **nerede** çalışacağını söyler. Metot adı **`Rpc` ile bitmek zorunda**, yoksa derleme hatası alırsın. |
| **SendTo.Server**            | Gövde sadece sunucuda çalışır. Client'tan sunucuya istek için.                                                |
| **SendTo.Everyone**          | Gövde herkeste çalışır (çağıran dahil).                                                                       |
| **SendTo.SpecifiedInParams** | Hedefi çağırırken seçersin, ör. `RpcTarget.Single(clientId, RpcTargetUse.Temp)` ile tek bir client.           |
| **RpcParams**                | Son parametre. Sunucu `rpcParams.Receive.SenderClientId` ile **isteği kimin gönderdiğini** öğrenir.           |
| **InvokePermission**         | RPC'yi kim çağırabilir? Varsayılan **Everyone**: herhangi bir client, başkasının nesnesinde bile çağırabilir! |

### Akış: client rengini değiştirmek istiyor
```
Client: [C] → RequestColorChangeRpc()          (gövde burada ÇALIŞMAZ)
        ↓ ağ
Sunucu: RequestColorChangeRpc gövdesi çalışır
        → gönderen bu küpün sahibi mi? (kontrol)
        → evet: colorIndex.Value++   (sunucu yazabilir)
        ↓ NetworkVariable
Herkes: OnValueChanged → renk değişir
```
RPC **isteği** taşır, NetworkVariable **sonucu** herkese dağıtır.

### RPC mi, NetworkVariable mı?
|                             | NetworkVariable              | RPC                                                   |
| --------------------------- | ---------------------------- | ----------------------------------------------------- |
| Ne taşır                    | **Durum** (renk, can, skor)  | **Olay / istek** (zıpla, ateş et, "rengimi değiştir") |
| Sonradan bağlanan görür mü? | **Evet**, güncel değeri alır | **Hayır**, olay geçmişte kaldı                        |
| Kim yazar / çağırır         | Yazma iznine göre            | Varsayılan: herkes                                    |

## Nasıl çalıştırılır
1. Sahneyi aç ve Play'e bas.
2. Editörde **Host**'a, virtual player'da **Client**'a bas.
3. Aşağıdaki deneyleri yap. Hem küplerin üstündeki etiketlere hem de iki pencerenin Console'una bak.

### Deney 1: Client sunucudan istiyor
**Client penceresinde [C]'ye bas.** Client'ın küpü iki ekranda da renk değiştirir. 1.5'te olmayan şey artık oluyor! Host'un Console'unda `[1.6 Sunucu] client 1 isteği → …` yazar: gövde **sunucuda** çalıştı ve sunucu gönderenin kim olduğunu biliyor.

Host'ta da [C]'ye bas: host'un küpü de değişir. Host sunucu olduğu için RPC kendi içinde, anında çalışır.

### Deney 2: Herkese olay gönder
Bir pencerede **[P]**'ye bas: o küp **iki ekranda da** bir kez zıplar. İki Console'da da `PulseRpc geldi` logu çıkar.

### Deney 3: Olay mı, durum mu?
Client'ı kapat. Host'ta **[C]** ile rengi değiştir, **[P]** ile birkaç kez zıplat. Sonra Client'ı tekrar bağla. Client **rengi doğru görür** (NetworkVariable). Ama zıplamaları **hiç görmez** (RPC olayları geçmişte kaldı). Kural: kalıcı olan her şey NetworkVariable, anlık olan her şey RPC.

## Kır
Sağ üstteki panelde **[V]** var. Sadece **host penceresinde** etkili, çünkü kontrol kodu sunucuda çalışır.

1. **Client penceresinde [X]'e bas:** Client, host'un küpünün rengini değiştirmeyi dener. Etikette kırmızı "Sunucu isteğini REDDETTİ!" yazar. Host'un Console'unda `REDDEDİLDİ` uyarısı çıkar. Sunucu, gönderenin (1) küpün sahibi (0) olmadığını gördü.
2. **Host penceresinde [V]'ye bas** (panelde "KAPALI" yazmalı). Kontrol kapandı.
3. **Client penceresinde tekrar [X]'e bas:** Host'un küpü **değişir**! Hile çalıştı. NGO buna izin verdi, çünkü RPC'nin varsayılan izni Everyone.
4. Host'ta **[V]** ile kontrolü geri aç.

Ders: **Client'a asla güvenme.** Sunucuya gelen her isteği sunucuda kontrol et. Basit durumlarda `[Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]` yazarak NGO'nun sahibi olmayanın çağrısını otomatik engellemesini de sağlayabilirsin.

## Kod turu
**`RpcPlayer.cs`**
- `RequestColorChangeRpc` (`SendTo.Server`): `SenderClientId` ile gönderene bakar, kontrol eder, `colorIndex`'i yazar. Reddederse `RejectedRpc`'yi sadece o client'a gönderir.
- `RejectedRpc` (`SendTo.SpecifiedInParams`): çağırırken `RpcTarget.Single(sender, RpcTargetUse.Temp)` ile hedef seçilir.
- `PulseRpc` (`SendTo.Everyone`): sadece `pulseStart`'ı ayarlar, zıplamayı `Update` oynatır.
- `Update()`: zıplama animasyonu her kopyada çalışır, tuşları sadece sahip okur. [X], sahibi olmadığı küpü bulup onun RPC'sini çağırır.

**`RpcLessonPanel.cs`**: tuş paneli ve [V] ayarı.

**Prefab:** `NetworkObject` + `NetworkTransform` (Owner, **Scale senkronu kapalı**) + `RpcPlayer`. Scale senkronu açık olsaydı zıplamayı NetworkTransform taşırdı ve RPC'nin etkisini göremezdin.

## Tuzaklar
- Metot adını `Rpc` ile bitirmemek: derleme hatası.
- RPC gövdesinin **çağrıldığı yerde** çalıştığını sanmak. `SendTo.Server` RPC'nin gövdesi client'ta hiç çalışmaz.
- Sunucuda gönderen kontrolü yapmamak: varsayılan izin Everyone, hile açık kalır.
- Kalıcı durumu RPC ile göndermek: sonradan bağlanan kaçırır. Durum için NetworkVariable kullan.
- Spawn olmadan (`IsSpawned` false iken) RPC çağırmak: gönderilmez.
- RPC parametresi olarak referans tipleri (`GameObject`, `string`…) göndermek. Değer tipleri gönder. Nesne için `NetworkObjectReference` var (ileride).

## Önceki / Sonraki
[← 1.5 – NetworkVariable](../../1_5_NetworkVariable/Docs/README.tr.md) · Sonraki: [1.7 – Spawn ve Despawn →](../../1_7_Spawn_Despawn/Docs/README.tr.md)
