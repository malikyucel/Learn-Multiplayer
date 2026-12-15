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
