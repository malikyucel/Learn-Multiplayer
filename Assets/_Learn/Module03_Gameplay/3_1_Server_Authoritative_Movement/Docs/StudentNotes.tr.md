# 3.1 – Sunucu Yetkili Hareket: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "Oyunda araba sürerken internet gidip geliyor, bir anda beni geriye atıyor. Bunun bu konuyla ilgisi var mı?"

Var, hem de tam bu konu. Buna **rubber banding** (lastik gibi geri çekilmek) denir. Sebebi: araba **sunucu yetkili**, ama oyun beklememek için **tahmin** (prediction) yapıyor.

```
Normalde:     tuşa bas → araba HEMEN gider (client tahmin ediyor)
              girdi sunucuya gider → sunucu da aynı yere gelir → sunucunun yeri ile tahmin aynı, düzeltme yok

İnternet gidince: sen sürmeye devam ediyorsun, araba senin ekranında ilerliyor (tahmin)
              ama girdilerin sunucuya ULAŞMIYOR → sunucuda araba durdu ya da yavaş gitti
İnternet gelince: sunucunun "gerçek" yeri geliyor → tahminin yanlışmış
              → client arabayı sunucunun yerine ÇEKİYOR → "geri atıldım"
```

| | Bizim 3.1 (tahmin yok) | O oyun (tahmin var) |
|---|---|---|
| İnternet iyiyken | Biraz gecikmeli hareket | Anında hareket |
| İnternet gidince | Araba **donar**, yerinde kalır | Araba gitmeye **devam eder** |
| İnternet gelince | Kaldığı yerden devam | **Geri atar** (düzeltme) |

[L] tuşu (yapay gecikme) bunun hafif halini gösteriyor: girdi geç gidince araba geç kalkıyor. Tahmin olmadığı için geri atma yok, sadece bekleme var.

Geri atılmak aslında iyi bir işaret: yerine **sunucu** karar veriyor, client'ın "ben buradayım" demesine izin verilmiyor. Client'a güvenilen bir oyunda geri atılmazdın, ama hileciler de istediği yere ışınlanabilirdi. Tahmin ve düzeltmeyi **3.2**'de yapacağız.
