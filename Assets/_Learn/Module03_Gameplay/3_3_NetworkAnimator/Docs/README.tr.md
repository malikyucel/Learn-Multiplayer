# 3.3 – NetworkAnimator

> **Modül 3 – Oynanış** · Sahne: `Scenes/3_3_NetworkAnimator.unity` · Script: `Scripts/AnimPlayer.cs` · Prefab: `Prefabs/AnimPlayer.prefab` · Animasyonlar: `Animations/` (4 klip + `AnimPlayer.controller`)
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Şimdiye kadar sadece **yeri** senkronladık (NetworkTransform). Ama bir oyuncu yürürken bacakları da oynamalı, zıplayınca herkes zıpladığını görmeli. Animasyonu da ağdan taşımamız gerek.

`NetworkAnimator` bunu yapar: sahibinin **Animator**'ını izler, değişen **parametreleri** ve **durum geçişlerini** herkese gönderir. Diğer bilgisayarlar aynı animasyonu kendileri oynatır.

Önemli fikir: Animasyonun kendisi (kareler, kemikler) ağdan **gitmez**. Sadece "Speed şimdi 1" ya da "Jump'a basıldı" gibi küçük bilgiler gider. Her bilgisayar animasyonu kendisi oynatır.

## Başlamadan önce
- [1.4 – Sahiplik ve Oyuncu Hareketi](../../../Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.tr.md): `IsOwner`, NetworkTransform (Owner).
- [3.1 – Sunucu Yetkili Hareket](../../3_1_Server_Authoritative_Movement/Docs/README.tr.md): Server ve Owner yetkisi farkı.
- Unity Animator temeli: Animator Controller, state (durum), parametre, transition (geçiş).

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Animator Controller** | Hangi durumda hangi animasyon oynar, durumlar arası nasıl geçilir: bir akış şeması. `Animations/AnimPlayer.controller`. |
| **State (durum)** | Bir animasyon: `Idle` (nefes alma), `Walk` (zıplaya zıplaya yürüme), `Jump`, `Spin`. |
| **Parametre** | Geçişleri seçen değişken. `Speed` (float), `Jump` ve `Spin` (trigger). |
| **Trigger** | Tek seferlik parametre: bir kez "basılır", Animator geçişi yapınca kendini sıfırlar. |
| **NetworkAnimator** | Animator'ı izler, değişeni ağa yollar. Prefab'da Animator'ın yanında durur. |
| **Authority Mode** | Kim gönderir? **Owner**: sahibi kendi Animator'ını değiştirir, NetworkAnimator yollar. **Server**: sadece sunucunun değişiklikleri yollanır. Bu derste **Owner**, çünkü hareket de Owner (NetworkTransform). |
| **`EnableParameterSynchronization`** | Bir parametreyi ağa göndermeyi açar/kapatır. Kır adımında kullanıyoruz. |

### Akış
```
Sahibi (WASD'ye basıyor):
  animator.SetFloat("Speed", 1)            ← Animator'a normal yazıyoruz
  NetworkAnimator: "Speed değişti (0 → 1)" → herkese gönder
  Animator: Speed > 0.1 → Idle'dan Walk'a geç (kendi ekranında)

Diğerleri:
  NetworkAnimator mesajı geldi → kendi Animator'larında Speed = 1
  Kendi Animator'ları: Speed > 0.1 → Walk                → aynı animasyon, kendi bilgisayarlarında

Sahibi [Space]:
  netAnimator.SetTrigger("Jump")           ← trigger'ı NetworkAnimator ÜZERİNDEN ver
  → kendi Animator'ında Jump + herkese "Jump" → herkesin küpü zıplar
```

### Neden trigger'ı NetworkAnimator'dan veriyoruz?
Float, int, bool **kalıcı** değerler: NetworkAnimator her kare "değişti mi?" diye bakar ve görür. Trigger ise bir anlık: Animator geçişi yapınca hemen sıfırlanır. Bu yüzden NGO trigger için ayrı bir yol veriyor: `networkAnimator.SetTrigger`. Kural basit:
- float / int / bool → `animator.SetFloat` / `SetInteger` / `SetBool`
- trigger → `networkAnimator.SetTrigger`

## Nasıl çalıştırılır
1. `Scenes/3_3_NetworkAnimator.unity` sahnesini aç. Play'e bas. Editörde **Host**, virtual player'da **Client**.
2. İki pencereyi yan yana koy. Her küpün üstünde `Speed=...` yazar: **o penceredeki** Animator'ın gördüğü değer.
3. Küpün önündeki küçük çıkıntı burnu. Dönme (Spin) bununla görünür.

### Deney 1: Yürüme (float parametre)
- Herhangi bir pencerede WASD ile yürü. Küp zıplaya zıplaya, sallanarak yürür (Walk). Durunca hafifçe nefes alır (Idle).
- Diğer pencereye bak: aynı küp orada da Walk oynuyor. Etiketteki `Speed` iki pencerede aynı.

### Deney 2: Zıpla ve dön (trigger)
- **[Space]**: küp zıplar. **[E]**: küp kendi etrafında döner.
- Diğer pencerede de aynısı olur. Yürürken bas: zıplama biter bitmez tekrar Walk'a döner.
- Panelde `Gönderilen trigger` sayısı artar.

### Deney 3: Animasyon ağdan gitmiyor, bilgi gidiyor
- Inspector'da sahibi olmayan bir küpün (örneğin host penceresinde client'ın küpü) Animator'ını seç, Animator penceresini aç (Window > Animation > Animator).
- Sahibi yürüdükçe o pencerede de Idle ↔ Walk geçişlerini görürsün. Her bilgisayar animasyonu **kendisi** oynatıyor, sadece parametreler ağdan geldi.

## Kır
### Kır 1: Speed'i ağa gönderme
1. Bir pencerede **dururken** **[K]**: `Speed ağa gidiyor mu: HAYIR (KIR)`.
2. Yürü: kendi pencerende küp Walk oynuyor. **Diğer pencerede** küp kayıyor ama **Idle** oynuyor, buz üstünde kayar gibi. Etikette `Speed=0`.
3. Neden: yer NetworkTransform ile gidiyor, ama animasyonu seçen `Speed` gitmiyor. İki ayrı şey, ikisinin de senkronlanması lazım.
4. **[K]** ile tekrar aç: diğer pencerede de Walk başlar.

### Kır 2: Başkasının Animator'ına doğrudan dokunmak
1. **[B]**: senin kodun, diğer oyuncuların Animator'ına doğrudan `animator.SetTrigger("Jump")` diyor.
2. **Bu pencerede** onlar zıplar. Diğer pencereye bak: **kimse zıplamadı**. Console: `[3.3] Başkalarının Animator'ına doğrudan Jump verdin...`
3. Neden: `Animator` sıradan bir Unity bileşeni, ağdan habersiz. Ona yazdığın sadece senin ekranını değiştirir. `networkAnimator.SetTrigger` da işe yaramazdı: o küpün sahibi değilsin, NGO isteği sessizce yok sayar.

Ders: Ağda görünmesini istediğin her şey **ağdan geçmeli**. Animator'a doğrudan yazmak "sadece bende" demek.

## Kod turu
**`AnimPlayer.cs`**
- `Update` (sadece sahibi): WASD ile yürür, `animator.SetFloat("Speed", 0 ya da 1)` yazar. `[Space]` / `[E]` → `netAnimator.SetTrigger(...)`.
- `[K]` → `netAnimator.EnableParameterSynchronization(SpeedHash, ...)`.
- `PokeOthersWrongWay` ([B]): diğer küplerin Animator'ına doğrudan trigger verir (yanlış yol).
- `Animator.StringToHash("Speed")`: parametre adını bir kere sayıya çeviririz, her kare string karşılaştırmayız.

**Prefab `AnimPlayer.prefab`**
- Kökte: NetworkObject, NetworkTransform (**Owner**), Animator (controller: `AnimPlayer.controller`, Apply Root Motion kapalı), NetworkAnimator (**Owner**, Animator alanı kökteki Animator), AnimPlayer.
- Çocuk `Body`: görünen küp. Animasyonlar **sadece Body**'yi oynatır (yukarı-aşağı, sallanma, dönme). Kökü NetworkTransform taşır. Animasyon kökü oynatsaydı NetworkTransform ile kavga ederdi.

**`AnimPlayer.controller`**: Idle ↔ Walk (`Speed > 0.1` / `< 0.1`), Any State → Jump (`Jump` trigger), Any State → Spin (`Spin` trigger), Jump/Spin bitince → Idle.

## Tuzaklar
- Trigger'ı `animator.SetTrigger` ile vermek: kendi ekranında çalışır, ağa güvenilir şekilde gitmez. Trigger için `networkAnimator.SetTrigger` kullan.
- Sahibi olmayan bir bilgisayarda Animator'a yazmak: sadece orada değişir (Kır 2). Owner modunda sadece sahibi, Server modunda sadece sunucu yazar.
- Server modunda client'tan animasyon değiştirmek isteyip RPC kullanmamak: client'ın yazdığı hiçbir yere gitmez. Server modunda client RPC ile sunucuya "zıpla" der, sunucu `SetTrigger` yapar.
- Animasyonla kökü (NetworkTransform'un taşıdığı nesneyi) oynatmak: iki sistem aynı transform için kavga eder. Görsel kısmı çocuğa koy.
- Root Motion: animasyon karakteri ileri itiyorsa (Apply Root Motion açık) yer animasyondan gelir. Bunu NetworkTransform ile birlikte kullanmak dikkat ister. Başlangıçta kapalı tut.
- Her kare değişen bir float (örneğin tam hız değeri 0.37, 0.38...) her kare ağa gider. Gerekmiyorsa yuvarla ya da sadece önemli değişimi yaz.

## Önceki / Sonraki
[← 3.2 – Gecikme ve Tahmin](../../3_2_Latency_Prediction/Docs/README.tr.md) · Sonraki: [3.4 – Fizik: NetworkRigidbody →](../../3_4_NetworkRigidbody/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
