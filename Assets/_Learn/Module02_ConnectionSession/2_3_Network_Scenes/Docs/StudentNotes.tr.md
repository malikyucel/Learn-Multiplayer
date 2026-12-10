# 2.3 – Ağ Üzerinden Sahne Yönetimi: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "Bonus birkaç tekrardan sonra sıfırlanıyor. Bunu kodda bulamadım, nasıl oluyor?"

Kodda bulamaman normal: "sayıp sıfırla" diye bir kod yok. İki ayrı şey üst üste geliyor.

### 1) "Bonus ekle"ye her basış YENİ bir kopya yükler
Additive yükleme "yoksa ekle" demek değil, "**bir tane daha** ekle" demek. Unity aynı sahneyi yan yana birden çok kez yükleyebilir, NGO da buna izin veriyor. Console'daki kayıtlar:
```
sunucu: 2_3_Bonus YÜKLENİYOR (Additive)   ← 1. basış
'Bonus işareti' spawn oldu
sunucu: 2_3_Bonus YÜKLENİYOR (Additive)   ← 2. basış: İKİNCİ kopya
'Bonus işareti' spawn oldu                ← ikinci bir işaret
... (4 kez)
```
Platformlar tam aynı yerde olduğu için ekranda **tek bir platform gibi** görünüyor, ama aslında üst üste 4 tane var. Panelde `Yüklü sahneler: 2_3_ArenaB, 2_3_Bonus, 2_3_Bonus, 2_3_Bonus, 2_3_Bonus` yazar.

### 2) "Ben sahne değiştirmedim ama hepsi silindi": panel kaydı (benim hatam)
Console'da 4. Bonus'tan sonra şu var:
```
sunucu: 2_3_ArenaB KALDIRILIYOR
sunucu: 2_3_ArenaA YÜKLENİYOR (Single)
```
Yani 5. basışta **Arena A (Single)** butonuna basılmış. Sen bilerek basmadın, fare yine aynı yerdeydi. Ne oldu?

Panelde `Yüklü sahneler: ...` satırı **butonların üstündeydi**. Her Bonus kopyası bu satıra bir `2_3_Bonus` daha ekliyor:
```
Yüklü sahneler: 2_3_ArenaB, 2_3_Bonus, 2_3_Bonus, 2_3_Bonus, 2_3_Bonus
```
Satır panele sığmayınca ikinci satıra taştı ve altındaki **bütün butonları bir satır aşağı itti**. "Bonus ekle"nin eski yerinde artık bir üst sıra, yani "Arena A (Single)" vardı.

Arena A'dayken bunu yaptığında NGO Arena A'yı **kaldırıp yeniden yükledi**: zemin yine mavi, o yüzden "sahne değişmedi ama Bonus'lar silindi" gibi göründü. (Arena B'deyken olduğunda ise zemin kırmızıdan maviye döner.)

**Düzeltme:** Butonlar artık panelin en üstünde, uzayan yazılar butonların altında. Yazı ne kadar uzarsa uzasın butonlar yerinden oynamaz.

Ders (ağdan bağımsız ama önemli): tıklanan şeylerin yeri, değişen içerikten etkilenmemeli.

### Single neden Bonus'ları siliyor?
Bu kısım NGO'nun normal davranışı. `LoadScene(..., Single)` yeni sahneyi yüklemeden önce Additive eklenen bütün sahneleri kaldırır. NGO'nun kaynağında `NetworkSceneManager.LoadScene` içinde:
```csharp
MoveObjectsToDontDestroyOnLoad();          // oyuncular ve kalıcı toplar kenara
UnloadAdditivelyLoadedScenes(sceneEventId); // Additive sahnelerin HEPSİ kalkar
```

### Peki "Bonus çıkar" neden sadece birini kaldırıyor?
```csharp
Scene scene = SceneManager.GetSceneByName(Bonus); // aynı adlı İLK sahneyi bulur
nm.SceneManager.UnloadScene(scene);                // sadece onu kaldırır
```
4 kopya varsa 4 kez basman gerekir.

### Gerçek oyunda
Genelde bir oda ya da harita **bir kez** eklenir. O yüzden yüklemeden önce kontrol edilir:
```csharp
if (SceneManager.GetSceneByName(Bonus).isLoaded) return; // zaten var, tekrar ekleme
```
Aynı sahneyi bilerek birden çok kez eklemek de mümkün (ör. her oyuncu grubu için ayrı bir oda kopyası), ama o zaman her kopyayı ayrı ayrı takip etmek gerekir.
