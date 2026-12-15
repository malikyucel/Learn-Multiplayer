# 3.4 – Fizik: NetworkRigidbody: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## Client sarı topların içinden geçiyor. Gerçek oyunlarda neden hiç içinden geçmiyoruz?

**Soru:** Fiziği sunucunun hesapladığını anladım. Ama client'ta sarı topların içinden geçtim, tepki gelene kadar. Gerçek oyunlarda (internet kesilmedikçe) hiçbir şeyin içinden geçmedim. Bu dengeyi nasıl ayarlıyorlar?

**Cevap:** Bizim sahnede içinden geçmenin asıl sebebi gecikme değil, **client'ta çarpışma hiç yok**.

Client'ta iki şey de kinematik:
- Senin küpün kinematik (bilerek yaptık: toplar seni itmesin diye).
- Sarı toplar kinematik (NetworkRigidbody yaptı: yeri ağdan gelsin diye).

Unity'de **kinematik + kinematik birbirini durdurmaz**. Senin bilgisayarında küp topa "çarpmıyor", içine giriyor. Topu itmek sadece sunucuda oluyor. Sunucu da senin küpünü biraz geriden görüyor (interpolation), yani sen topun içine girmişken sunucuya göre henüz değmemişsin. Gecikme küçük olsa bile bu farkı görürsün.

Gerçek oyunlar bunu üç yolla çözer. Genelde birlikte kullanırlar:

**1. Oyuncunun hareketi kendi çarpışmasını yapar (en yaygın).**
Oyuncu kinematik bir Rigidbody ile değil, **CharacterController** gibi kendi çarpışma kontrolü olan bir şeyle yürür. Her adımda "önümde bir şey var mı?" diye bakar (sweep / raycast). Top kinematik olsa bile collider'ı orada, oyuncu ona **takılır**, içine giremez. Top sunucudan cevap gelince kıpırdar. O ana kadar sen "ağır bir topa yaslanmış" gibi olursun. 30–60 ms'lik bir bekleme hissedilmez, içinden geçme ise hemen göze batar. Bu yüzden önce engellemek, sonra sunucunun itmesini beklemek tercih edilir.

**2. Topu kısa süre client'a vermek (sahiplik devri).**
Topa değen oyuncu topun **sahibi** olur (1.8'deki ownership change). NetworkRigidbody Owner modunda fizik artık **senin** bilgisayarında çalışır. İtme anında olur, diğerleri sonucu alır. Bırakınca sahiplik sunucuya döner. Bedeli: o sırada iki oyuncu aynı topa vurursa kim haklı? Hileye de açık.

**3. Fiziği client'ta da tahmin etmek (prediction + rollback).**
3.2'deki tahminin fizik hali. Client topu da kendisi simüle eder, sunucunun cevabı gelince farkı düzeltir ("geri sar, tekrar oynat"). Araba-top oyunları gibi topun her şey olduğu oyunlar bunu yapar. En akıcısı ama en zoru: bütün fiziği geri sarabilmek gerekiyor.

**İnternet kesilince neden içinden geçiyorsun?** O oyunlarda 1. yol kullanılıyor olsa bile, sunucunun yolladığı yerler gelmeyince nesneler eski yerlerinde donar ya da tahminle ilerler. Bağlantı gelince herkes birden doğru yere çekilir (3.2'deki geri atılma). O sırada çarpışmalar da yanlış yerde hesaplanmış olur.

Kısacası: **dokunmayı yerelde engelle** (anında), **sonucu sunucudan al** (biraz sonra). Bizim derste birincisi yok, bu yüzden içinden geçiyorsun.

## Top sahip değiştirmiyor ama akıcı: top nerede hesaplanıyor? Arabalar neden birbirinin içinden geçmiyor?

**Soru:** Arabalarla top oynanan bir oyunda top sahip değiştirmiyor ama oyun çok akıcı. Top nerede hesaplanıyor? Bir araba oyununda da gerçek bir oyuncunun arabasına çarptım: içinden geçmedi, çarpışma hesaplandı. Bunlar nasıl oluyor?

**Cevap:** İkisinde de aynı fikir var: **fiziği HERKES hesaplıyor, ama hakem sunucu.** Bizim derste client'ta hiç fizik yok (her şey kinematik). Bu oyunlarda client her şeyi kendisi de simüle ediyor, sunucu da düzeltiyor. 3.2'deki tahmin + düzeltmenin fizik hali.

### Top oyunu: herkes topu tahmin ediyor, sunucu karar veriyor
- **Sunucu** topun ve bütün arabaların gerçek fiziğini hesaplar. Gol olup olmadığına o karar verir.
- **Senin bilgisayarın** da aynı fiziği çalıştırır: senin araban, top ve diğer arabalar. Hem de sunucudan biraz **ileride** (gecikme kadar). Topa vurduğunda top senin ekranında **hemen** fırlar.
- Sunucudan "şu anda (biraz önce) top buradaydı" bilgisi gelince client **geri sarar**: o anın durumuna döner ve oradan bugüne kadar fiziği **tekrar oynatır** (rollback). 3.2'deki "bekleyen girdileri tekrar oynat"ın aynısı, sadece bütün fizik dünyası için.
- **Top neden iyi tahmin ediliyor?** Kimse dokunmazken topa sadece yerçekimi ve sekmeler etki eder. Bunlar tahmin edilebilir. Hata, **başka bir oyuncu** topa beklenmedik şekilde vurunca çıkar: onun girdisini sen bilmiyorsun, "aynı tuşa basmaya devam ediyor" diye tahmin ediyorsun. Yanlışsa top birkaç karede yumuşakça doğru yere çekilir. Bazen "topa vurdum ama gitmedi" hissi tam bu düzeltmedir.
- Bunun için fizik çok sık (saniyede 60–120 adım) ve her bilgisayarda **neredeyse aynı** çalışacak şekilde ayarlanır. Geri sarıp tekrar oynatmak pahalı, motor bunun için özel yazılır.

### Arabalar çarpışınca: senin ekranında diğer araba da "katı"
- Senin bilgisayarında diğer oyuncunun arabası da bir fizik gövdesi, collider'ı var. Senin araban (tahmin ettiğin, kinematik olmayan) ona **gerçekten çarpar**: içinden geçmez, ikiniz de sekersiniz.
- Diğer arabanın yeri tahmin: son bilinen hız ve girdiyle ileri taşınır (extrapolation). Tahmin doğruysa çarpışma iki ekranda da aynı olur.
- Çarpışmanın **gerçek sonucunu** sunucu hesaplar. Senin tahminin biraz farklıysa araban birkaç karede düzeltilir. "Çarpıştık ama tuhaf sektik" anları bu düzeltmedir.
- Bazı yarış oyunları daha basit yol seçer: her oyuncu **kendi arabasının** sahibidir (1.4 gibi, Owner). Çarpışınca her bilgisayar sadece kendi arabasını iter. İki taraf tam aynı sonucu bulmaz ama yeterince yakındır. Hileye açık ama akıcı.

### Bizim dersle farkı
```
Bizim 3.4:       client'ta fizik YOK  → sen kinematik, toplar kinematik → içinden geçersin, sonuç sunucudan gelir
Bu oyunlar:      client'ta fizik VAR  → her şeyi kendin simüle edersin → anında çarpışma
                 + sunucu hakem       → farkı geri sarıp düzeltirsin (rollback)
```

Yani "sahip değiştirmeden akıcı" olmanın sırrı: herkes topu **kendi ekranında tahmin ediyor**, ama topun **gerçek** sahibi hep sunucu.
