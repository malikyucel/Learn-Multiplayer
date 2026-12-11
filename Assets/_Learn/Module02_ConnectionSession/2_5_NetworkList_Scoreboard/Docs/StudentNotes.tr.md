# 2.5 – NetworkList: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "Bir oyunda envanter hilesi satılıyordu. Biz bile client'ın yazmasını bu kadar basit engellerken, büyük bir oyunda bu nasıl olabilir?"

### Önce bizim korumamız: iki kat var
Deney 6'da ([Y]) gördüğün kırmızı hata **client'ın kendi içinde** çıkıyor (`Scores.Add` → `CannotWrite`). Hileci client'ın kodunu değiştirebilir, bu kontrolü atlayabilir, kendi bilgisayarında istediği baytları gönderebilir.

Asıl koruma **sunucuda**. NGO, client'tan gelen bir değişiklik mesajında yazma iznine bakıyor. İzin yoksa mesajı okumadan atlıyor ve uyarı basıyor: `Client wrote to NetworkVariable without permission` (`NetworkVariableDeltaMessage.cs`). Yani client ne gönderirse göndersin, sunucudaki liste değişmez. Sunucudaki liste değişmezse diğer oyunculara da bir şey gitmez.

**Kural:** Client'taki kontrol dürüst client'ın hata yapmasını engeller. Hileciyi sadece **sunucudaki** kontrol durdurur.

### Peki o "envanter hilesi" nasıl oluyor?
Genelde şu durumlardan biri:

| Durum | Ne oluyor | Bizim derste karşılığı |
|---|---|---|
| **Sadece görüntü** | Hile client'ın belleğindeki kopyayı değiştirir. Hilecinin ekranında eşya var görünür. Sunucuda yok, diğer oyuncular görmez, eşya bir işe yaramaz ya da oyun düzelince kaybolur. | Kır adımındaki [K] kopyası: ekranda başka, gerçek listede başka. |
| **Sunucu client'a güveniyor** | Eski oyunların bir kısmında bazı kararlar client'ta veriliyordu (performans, eski tasarım, acele). Sunucu "client ne derse o" diyorsa hile gerçekten çalışır. | Parayı client "ben aldım" diye söyleseydi ve sunucu inansaydı. Biz bunun yerine `CheckPickups`'ta sunucuya baktırdık. |
| **Sunucuda mantık hatası** | Kontroller var ama bir açık kalmış. Ör. aynı isteği çok hızlı iki kez göndermek, eşyayı iki kez verdirmek (duplication). | 2.1'deki kural: client'tan gelen her isteği sunucu kontrol eder. Ama kontrolün kendisi yanlış yazılabilir. |
| **Satıcı yalan söylüyor** | Hile satanlar çok abartır. Videoda görünen şey sadece görüntü hilesi olabilir. | – |

### Yaşanmış örnek: "Hileci odadaki herkesi bir anda, hepsini kafadan vurdu. Karşısında kimse yoktu."
Bu, **"sunucu client'a güveniyor"** durumunun gerçek bir örneği. Büyük ihtimalle vuruş kararı client'taydı:

```
Client'ta karar (hileye açık):   client → sunucu: "Oyuncu 3'ü kafadan vurdum"  → sunucu: "tamam, öldü"
Sunucuda karar (güvenli):        client → sunucu: "şu yöne ateş ettim"          → sunucu kendisi bakar: arada duvar var mı, o yön kafaya denk geliyor mu?
```

Hile client'a "herkesi kafadan vurdum" mesajlarını yollatıyor. Sunucu kontrol etmediği için herkes ölüyor. Karşında kimsenin olmaması da bunu gösteriyor: sunucu "bu oyuncu onu görebilir mi?" diye bakmıyor.

**Oyunlar neden böyle yapıyor?** Gecikme yüzünden. Sunucu karar verirse, client'ın ekranında gördüğü yer ile sunucunun bildiği yer biraz farklıdır. "Tam üstüne ateş ettim ama vurmadı" şikayetleri gelir. Client'a güvenmek kolay ve akıcı hissettirir, ama hileye kapı açar. Doğru çözüm sunucunun **geçmişe dönüp bakması** (lag compensation): "client ateş ettiğinde ekranında herkes neredeydi?" diye hesaplamak. Bu zordur. Modül 3.2'de gecikmeye bakacağız.

Not: Bu, o oyunda **vuruşların** client'a güvenilerek yapıldığını gösterir. Envanter gibi diğer şeylerin de öyle olduğunu tek başına kanıtlamaz. Her sistem ayrı yazılır, biri güvenli diğeri açık olabilir.

### Özet
- Bir şey **sunucuya** aitse (puan, envanter, para) ve kararı sunucu veriyorsa, client'ı değiştirmek onu gerçekten değiştirmez.
- Hile ya ekranda kalır ya da oyunun bir yerinde sunucunun client'a güvendiğini ya da bir kontrolü unuttuğunu gösterir.
- Bu yüzden bu seride sürekli "client'a güvenme, karar sunucunun" diyoruz (2.1, 2.4 `SetCardRpc`, 2.5 `CheckPickups`).
