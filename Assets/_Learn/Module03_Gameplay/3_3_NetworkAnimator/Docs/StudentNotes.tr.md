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
