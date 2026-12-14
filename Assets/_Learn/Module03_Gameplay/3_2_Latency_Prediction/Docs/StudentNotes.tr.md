# 3.2 – Gecikme ve Tahmin: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "[M] çalışmadı, her türlü çamur yavaşlattı."

[M] çalışıyor, ama düzeltme açıkken etkisi "yavaşlamamak" olarak görünmez. Çünkü:

```
Her tick:  client tahmini: tam hızla ilerle (çamuru bilmiyor)
           sunucu cevabı: "çamurdaydın, yavaş gittin" → küp sunucunun yerine bağlanır
Sonuç:     küp sunucunun hızıyla (yavaş) ilerler, sadece onun biraz önünde
```

Düzeltme, client'ın sunucudan **kaçmasına izin vermiyor**. Sunucuyu geçemezsin. Sunucu yetkisi tam olarak bu demek.

[M]'nin farkı nerede görünür:

| | [M] evet (biliyor) | [M] hayır (bilmiyor) |
|---|---|---|
| Çamurda yürürken | Yavaş | Yine yavaş (düzeltme yüzünden) |
| Çamurda W'yi bırakınca | Olduğu yerde durur | ~1 m **geri çekilir** |
| Düzeltme sayısı | Artmaz | Her tick artar |
| [K] ile düzeltme kapalıyken | Yavaş | **Hiç yavaşlamaz**, hayaletten kaçar |

Not: Deney 3 README'de önce yanlış anlatılmıştı ("titreyerek ilerler"). Bu soru üzerine düzeltildi.
