# 1.3 – NetworkObject ve Yaşam Döngüsü: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "NetworkObject'teki Ownership tipleri neye göre seçilir, amacı ne? Ayarlarda bilinmesi gerekenler neler?"

### Ownership bayrakları bizim projede **işe yaramıyor**
Inspector'daki **Ownership** listesi (Distributable, Transferable, Request Required, Session Owner) sadece **Distributed Authority** (dağıtık yetki) modunda çalışır. Bu modda sunucu yoktur. Nesnelerin yetkisi oyuncular arasında paylaştırılır, bu bayraklar da paylaştırmanın kurallarını koyar.

Biz bütün derslerde **Client-Server** kullandık (NetworkManager → Network Topology = Client Server). Bu modda:
- Sahipliği **sadece sunucu** değiştirir: `NetworkObject.ChangeOwnership(clientId)` ve `RemoveOwnership()` (1.8).
- Client sahiplik istiyorsa sunucuya RPC gönderir, kararı sunucu verir.
- Ownership bayraklarının **hiçbir etkisi yoktur**. Projedeki bütün prefab'larda varsayılan değer (Distributable) duruyor ve hiçbir şeyi değiştirmiyor.

Bu alan Inspector'da 4.1'den sonra görünmeye başladı, çünkü Multiplayer Services paketini o derste ekledik. Paket yokken NGO bu alanı gizliyor.

### Bayrakların anlamı (Distributed Authority için)
| Bayrak | Anlamı | Örnek |
|---|---|---|
| **None** (hiçbiri seçili değil) | Sahiplik sabit, kimse alamaz. | Oyuncunun kendi karakteri |
| **Distributable** | Bir oyuncu girince ya da çıkınca nesne başka bir oyuncuya **otomatik** devredilir. | Sahnedeki düşmanlar: yük oyunculara dağılsın |
| **Transferable** | Başka bir oyuncu sahipliği **sormadan, hemen** alabilir. | Yerdeki top, herkes kapabilir |
| **Request Required** | Önce sahibinden **istenir**. Sahibi onaylarsa devredilir. | Bir araç: şoför izin vermeli |
| **Session Owner** | Sadece oturumun sahibi (DA'daki "host gibi" oyuncu) sahip olabilir. | Oyun kuralları, skor yöneticisi |

**Nasıl seçilir?** "Bu nesnenin sahibi oyun sırasında değişmeli mi? Değişecekse, otomatik mi, serbestçe mi, izinle mi?" Bu soruya verdiğin cevap bayrağı belirler.

### Bilinmesi gereken ayarlar (Client-Server'da çalışanlar)
| Ayar | Varsayılan | Ne işe yarar |
|---|---|---|
| **Synchronize Transform** | Açık | Yeni katılan client'a nesnenin pozisyonu, dönüşü ve boyutu gönderilir. Pozisyonu hiç önemsiz olan nesnelerde (örn. skor yöneticisi) kapatılıp trafik azaltılabilir. Hareketi sürekli senkronlamak ise NetworkTransform'un işi (3.1). |
| **Active Scene Synchronization** | Kapalı | Aktif sahne değişince nesne yeni sahneye taşınır. |
| **Scene Migration Synchronization** | Açık | Sunucu nesneyi başka sahneye taşırsa client'larda da taşınır. |
| **Spawn With Observers** | Açık | Kapalıysa nesne spawn olunca **kimse görmez**. Kimin göreceğini `NetworkShow(clientId)` ile sen seçersin (örn. sadece bir oyuncunun görebileceği bir eşya). |
| **Dont Destroy With Owner** | Kapalı | Kapalıyken sahibi oyundan çıkınca nesne **silinir**. Açıkken nesne kalır, sahipliği sunucuya geçer. Elde taşınan eşyalarda (1.8) açık olmalı, yoksa oyuncu çıkınca eşya da kaybolur. |
| **Auto Object Parent Sync** | Açık | `transform.SetParent` ile yapılan parent değişikliği client'lara otomatik gider. Parent da NetworkObject olmalı. |
| **Sync Owner Transform When Parented** | Açık | Parent değişince owner'ın pozisyonu da sunucununkine eşitlenir. |
| **Allow Owner To Parent** | Kapalı | Owner, nesneyi sunucuya sormadan kendisi parent'layabilir. |
| **Always Replicate As Root** | Kapalı | Nesne bir parent'ın altında olsa bile client'larda en üstte (parent'sız) oluşur. |

### Inspector'da sadece okunan bilgiler (Play'de)
`GlobalObjectIdHash` (prefab kimliği, sunucu ve client'ta aynı olmalı), `NetworkObjectId`, `OwnerClientId`, `IsSpawned`, `IsOwner`, `IsLocalPlayer`, `IsPlayerObject`, `IsSceneObject`. Test sırasında "bu nesne kimin, spawn oldu mu?" sorusuna buradan bakabilirsin.

### Kurallar
- NetworkObject her zaman nesnenin **en üstünde** olur. Altındaki NetworkBehaviour'lar onu kullanır.
- Prefab'lar NetworkManager'ın prefab listesinde olmalı. Sahneye elle konmuş (in-scene) nesneler listede olmasa da olur.
- Client-Server'da sahiplik **sadece sunucuda** değiştirilir.
