# 2.3 – Ağ Üzerinden Sahne Yönetimi: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## Sahne modları nelerdi?

`LoadScene`'e verilen `LoadSceneMode` iki tane:

| Mod | Ne yapar? | Bu derste |
|---|---|---|
| **Single** | Açık sahnelerin **hepsini** kaldırır (Additive olanlar dahil), yenisini yükler. | Arena A / Arena B butonları |
| **Additive** | Mevcut sahneler kalır, yenisi **yanına** eklenir. | Bonus ekle |

Additive eklenen sahneyi kaldırmak için ayrı bir mod yok, `UnloadScene(scene)` kullanılır (Bonus çıkar).

Sahne değişirken objelere ne olur:
- Oyuncular ve `destroyWithScene: false` ile spawn edilenler (beyaz top) yeni sahneye taşınır.
- `destroyWithScene: true` olanlar (kırmızı top) ve sahnenin içindeki objeler (işaretler) sahneyle birlikte gider.
- NetworkManager DontDestroyOnLoad'da olduğu için hiç etkilenmez.

## "Bonus ekle"ye birden çok basınca ne oluyor?

### Her basış YENİ bir kopya yükler
Additive yükleme "yoksa ekle" demek değil, "**bir tane daha** ekle" demek. Unity aynı sahneyi yan yana birden çok kez yükleyebilir, NGO da buna izin veriyor. Console'daki kayıtlar:
```
sunucu: 2_3_Bonus YÜKLENİYOR (Additive)   ← 1. basış
'Bonus işareti' spawn oldu
sunucu: 2_3_Bonus YÜKLENİYOR (Additive)   ← 2. basış: İKİNCİ kopya
'Bonus işareti' spawn oldu                ← ikinci bir işaret
... (4 kez)
```
Platformlar tam aynı yerde olduğu için ekranda **tek bir platform gibi** görünüyor, ama aslında üst üste 4 tane var. Panelde `Yüklü sahneler: 2_3_ArenaB, 2_3_Bonus, 2_3_Bonus, 2_3_Bonus, 2_3_Bonus` yazar.

### Arena'ya geçince (Single) hepsi birden gider
`LoadScene(..., Single)` yeni sahneyi yüklemeden önce Additive eklenen bütün sahneleri kaldırır. NGO'nun kaynağında `NetworkSceneManager.LoadScene` içinde:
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
