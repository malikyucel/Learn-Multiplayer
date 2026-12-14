# 3.3 – NetworkAnimator: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## Neden pozu (kemiklerin yerini) göndermiyoruz da parametre gönderiyoruz? Poz daha ucuz olmaz mı?

**Soru:** Fizikte sonucu (yeri) gönderiyoruz. Animasyonda da her bilgisayar kendisi oynatmak yerine direkt pozu göndersek daha az maliyetli olmaz mı?

**Cevap:** Tam tersi: poz çok **pahalı**, parametre çok **ucuz**.

**1. Boyut.** Bir insan karakterinde 50–70 kemik var. Her kemik için yön (4 sayı) ve çoğu zaman yer (3 sayı):
```
Poz:        60 kemik × ~28 bayt ≈ 1.700 bayt  → saniyede 30 kez ≈ 50 KB/sn, tek oyuncu için
Parametre:  Speed = 1 → ~8 bayt             → sadece DEĞİŞİNCE (yürümeye başlayınca, durunca)
```
10 oyunculu bir odada poz göndermek saniyede yarım megabayt eder. Parametreyle neredeyse sıfır.

**2. Akıcılık.** Poz saniyede 30 kez gelir, ekran 144 FPS. Arayı doldurmazsan animasyon kesik görünür (3.2b'deki araba sorunu, ama şimdi her kemikte). Parametre gelince ise her bilgisayar animasyonu **kendi FPS'inde**, tam akıcı oynatır.

**3. Neden fizikte sonucu gönderiyoruz da animasyonda göndermiyoruz?** Fark şu:
- **Animasyon tahmin edilebilir:** Aynı klip + aynı parametre + aynı zaman = her bilgisayarda **aynı poz**. Sonucu göndermeye gerek yok, herkes kendisi hesaplayabilir.
- **Fizik tahmin edilebilir değil:** Küçük ondalık farklar, çarpışma sırası... İki bilgisayar aynı topu atsa bir süre sonra farklı yerlere düşer. Bu yüzden fizikte sunucu hesaplar ve **sonucu** (yeri) gönderir.

Kısacası: herkes aynı sonucu bulabiliyorsa **sebebi** gönder (parametre). Bulamıyorsa **sonucu** gönder (yer).

**Peki poz hiç gönderilmez mi?** Gönderilir, ama az:
- **Ragdoll** (ölünce yere yığılan vücut): fizik sürüyor, sonucu tahmin edilemez. Bazı oyunlar birkaç ana kemiği gönderir, çoğu ise ragdoll'u hiç senkronlamaz, her bilgisayarda farklı düşer. Nasılsa sadece görüntü.
- **Nereye bakıyor / nişan alıyor:** Bütün kemikler değil, tek bir **yön** (bir parametre) gönderilir. Her bilgisayar kolu ve kafayı o yöne kendisi çevirir (IK).

Bir inceliği de var: animasyon iki bilgisayarda birkaç kare kaymış olabilir. Görüntü için önemsiz. Ama "kafadan vurdu mu?" gibi bir karar o kemiklere bağlıysa sunucu kendi hesabına bakar, client'ın gördüğüne değil (2.5 notlarındaki hile konusu).

## Animasyon bilgisi karşıya kod tarafında nasıl gidiyor, orada nasıl çalışıyor?

**Soru:** Benim animasyon bilgim karşıya nasıl gidiyor ve orada nasıl çalışır hale geliyor?

**Cevap:** NetworkAnimator'ın içinde sihir yok. Bildiğimiz iki şeyi yapıyor: **"değişti mi?" diye bakmak** ve **RPC göndermek**. Aynı işi kendimiz yazsaydık şöyle olurdu:

```csharp
// "Mini NetworkAnimator": sadece Speed ve Jump için, kendimiz yazsaydık
public class MiniNetAnimator : NetworkBehaviour
{
    Animator animator;
    float lastSentSpeed;

    void Update()
    {
        if (!IsOwner) return;                       // sadece sahibi gönderir

        // 1) GÖNDEREN: her kare "Speed değişti mi?" diye bak
        float speed = animator.GetFloat("Speed");
        if (speed != lastSentSpeed)                 // değiştiyse...
        {
            lastSentSpeed = speed;
            SpeedRpc(speed);                        // ...herkese yolla (~8 bayt)
        }
    }

    public void Jump()                              // trigger'ı biz çağırıyoruz
    {
        animator.SetTrigger("Jump");                // kendi ekranımda zıpla
        JumpRpc();                                  // herkese "zıpla" de
    }

    // 2) ALAN: mesaj gelince kendi Animator'ına aynı değeri yaz
    [Rpc(SendTo.NotMe)]
    void SpeedRpc(float speed) => animator.SetFloat("Speed", speed);

    [Rpc(SendTo.NotMe)]
    void JumpRpc() => animator.SetTrigger("Jump");
}
```

Karşı tarafta animasyonu **çalışır hale getiren** şey NGO değil, **o bilgisayardaki Animator**. Mesaj sadece `animator.SetFloat("Speed", 1)` yapıyor. Sonrası bildiğin Unity: o bilgisayarın Animator'ı da aynı controller'a sahip, "Speed > 0.1 ise Walk'a geç" kuralını görüyor ve Walk klibini kendi FPS'inde oynatıyor. İki bilgisayarda aynı controller + aynı parametre = aynı animasyon.

```
SENİN BİLGİSAYARIN                                  ARKADAŞININ BİLGİSAYARI
animator.SetFloat("Speed", 1)
NetworkAnimator: "Speed 0'dı, şimdi 1"  ──RPC──►    NetworkAnimator mesajı aldı
                                                    animator.SetFloat("Speed", 1)
Animator: Speed > 0.1 → Walk                        Animator: Speed > 0.1 → Walk
Walk klibi oynuyor                                  Walk klibi oynuyor (kendi FPS'inde)
```

**Gerçek NetworkAnimator'da bunun karşılıkları** (NGO kaynak kodu, `NetworkAnimator.cs`):
- Her karenin başında sahibi `CheckForAnimatorChanges()` çalıştırır. Bizim `Update`'teki "değişti mi?" kontrolü bu.
- İçinde `CheckParametersChanged()`: bütün float/int/bool parametreleri son gönderilen değerle karşılaştırır. Değişen varsa `SendParametersUpdate()` → RPC.
- Client sahibiyse mesaj önce sunucuya gider (`SendServerParametersUpdateRpc`). Sunucu kendi kopyasına uygular ve diğer client'lara iletir. Client'lar birbirine doğrudan bağlı değil, hep sunucu üstünden (1.6 RPC dersi).
- Alan tarafta `UpdateParameters()` → `m_Animator.SetFloat(...)`. Bizim `SpeedRpc` bu.
- `SetTrigger` → `SendServerAnimTriggerRpc` → alan tarafta Animator'a trigger. Bizim `JumpRpc` bu.
- Fazladan bir şey daha yapıyor: **durum geçişlerini** de izler (`CheckForStateChange`). Örneğin "Idle'dan Walk'a geçiyorum, geçişin %30'undayım" bilgisini gönderir, alan taraf `CrossFade`/`Play` ile aynı yere atlar. Böylece iki bilgisayar kayarsa ya da oyuna sonradan katılan biri gelirse doğru animasyondan başlar.

Kır 1'de ([K]) olan da bu yüzden: `EnableParameterSynchronization(Speed, false)` deyince NetworkAnimator `Speed`'i "değişti mi?" listesinden çıkarıyor. RPC hiç gitmiyor, karşıdaki Animator'da Speed 0 kalıyor, o da Idle oynatıyor.
