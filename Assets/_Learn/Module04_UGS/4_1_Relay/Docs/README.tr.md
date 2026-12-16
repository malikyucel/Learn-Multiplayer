# 4.1 – Relay: Port Açmadan İnternetten Bağlanmak

> **Modül 4 – İnternet Üzerinden Oynamak (Unity Gaming Services)** · Sahne: `Scenes/4_1_Relay.unity` · Script: `Scripts/RelayPanel.cs` · Oyuncu prefab'ı: 2.5'teki `ScorePlayer.prefab` (sadece yürüyen küp)
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Şimdiye kadar client hep `127.0.0.1`'e, yani **kendi bilgisayarına** bağlandı. Arkadaşınla internetten oynamak istersen iki duvar var:
1. Arkadaşının **IP adresini** bilmen gerekir. Ev IP'leri değişir, paylaşmak da güvenli değil.
2. Evdeki **modem** dışarıdan gelen bağlantıyı içeri almaz. Host'un modeminde **port açmak** gerekir. Çoğu kişi bunu bilmez ya da yapamaz.

**Relay** iki duvarı birden aşar: Unity'nin internetteki bir sunucusu ortada **postacı** olur. Host da client da Relay'e **dışarıya doğru** bağlanır (modemler buna izin verir). Relay paketleri birinden alıp diğerine taşır. IP yerine **6 harflik bir katılma kodu** paylaşılır.

En güzel yanı: NGO'nun geri kalanı **hiç değişmiyor**. RPC, NetworkVariable, spawn... hepsi aynı. Sadece paketlerin yolu değişiyor.

## Başlamadan önce
- [1.1 – NetworkManager ve Başlatma Modları](../../../Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/README.tr.md): StartHost / StartClient, UnityTransport, adres ve port.
- **Unity hesabı ve bulut projesi:** Bu proje zaten bir Unity Cloud projesine bağlı (Edit > Project Settings > Services). Bağlı değilse Relay çalışmaz.
- **Paket:** `com.unity.services.multiplayer` (Relay + Authentication + Lobby/Sessions hepsi içinde). Bu derste projeye eklendi.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **UGS (Unity Gaming Services)** | Unity'nin internetteki hizmetleri: Relay, Lobby, Authentication... Ücretsiz bir kullanım kotası var. |
| **`UnityServices.InitializeAsync`** | UGS'yi başlatır. Her şeyden önce bir kere. |
| **Anonim giriş** | `SignInAnonymouslyAsync`: şifresiz, otomatik bir oyuncu hesabı. Relay "kim istiyor?" diye bilmek ister. |
| **Profil** | Aynı bilgisayarda birden fazla anonim oyuncu olsun diye. Multiplayer Play Mode'da her pencereye ayrı profil veriyoruz. |
| **Allocation (yer ayırtma)** | Host Relay'de "bana bir oda ayır, en fazla 3 kişi gelecek" der. `CreateAllocationAsync(3)`. |
| **Katılma kodu (join code)** | Ayrılan odanın 6 harflik adı. `GetJoinCodeAsync`. Arkadaşına bunu verirsin. |
| **JoinAllocation** | Client kodu verip odaya katılır. `JoinAllocationAsync(kod)`. |
| **`SetRelayServerData`** | Transport'a "doğrudan bağlanma, şu Relay sunucusu üzerinden git" der. **Unutulursa** Relay boşa gider (Kır). |
| **DTLS** | Şifreli UDP. Relay ile kullandığımız protokol (`"dtls"`). |

### Akış
```
HOST                                          RELAY (Unity'nin sunucusu)                   CLIENT
InitializeAsync + anonim giriş                                                            InitializeAsync + anonim giriş
CreateAllocationAsync(3) ──────────────────►  oda ayrıldı
GetJoinCodeAsync ──────────────────────────►  kod: "K7P2QX"
SetRelayServerData(allocation)
StartHost ── dışarı doğru bağlan ──────────►  ◄────────── dışarı doğru bağlan ──────────  JoinAllocationAsync("K7P2QX")
                                                                                         SetRelayServerData(join)
                                                                                         StartClient
            ◄═════════ bütün NGO mesajları Relay üzerinden gider gelir ═════════►
```

## Nasıl çalıştırılır
1. `Scenes/4_1_Relay.unity` sahnesini aç. Play'e bas. İki pencerede de üst satırda `Giriş yapıldı. Oyuncu kimliği: ...` yazmasını bekle (bir iki saniye). İki pencerenin kimliği **farklı** olmalı.
2. **Editörde (host)**: **Host (Relay)**. Büyük harflerle `Katılma kodu: XXXXXX` çıkar. **Kodu kopyala**.
3. **Virtual player'da (client)**: **Paste** (ya da kodu elle yaz), sonra **Client (Relay) – katıl**.
4. WASD ile yürü. Her şey önceki derslerdeki gibi.

> **Hata alırsan:** Konsolda Relay için "yetki yok / not enabled / 403" gibi bir hata çıkarsa Relay bu bulut projesinde açık değil demektir. Tarayıcıda cloud.unity.com → **Learn Multiplayer** projesi → **Relay** → etkinleştir. Ücretsiz kota bu ders için fazlasıyla yeter.

### Deney 1: Neyin değiştiğine bak
- Panelde **Transport'un kullandığı adres** ve **Relay sunucusu**: artık `127.0.0.1` yok. İki pencere de internetteki aynı Relay sunucusuna bağlı, birbirlerine değil.
- Client'ta **Ping (RTT)**: önceki derslerde 0–1 ms idi. Şimdi onlarca ms. Paketler aynı bilgisayardan çıkıp internetteki sunucuya gidip geri geliyor. Relay'in bedeli bu: biraz gecikme.
- Bunu 3.2'deki gecikme deneyleriyle karşılaştır: orada gecikmeyi elle ekliyorduk, burada gerçek.

### Deney 2: Gerçekten internetten (isteğe bağlı)
- Bir build al: File > Build Profiles. Sahne listesinde sadece `4_1_Relay` işaretli olsun (ilk sahne o açılır). Windows için Build.
- Build'i arkadaşına gönder. Sen editörde Host ol, kodu ona yaz. O build'i açıp kodla katılsın.
- Port açmadın, IP söylemedin. Sadece 6 harf.

## Kır
### Kır 1: Relay verisini transport'a vermeyi unut
1. Host'u normal başlat (kodu al).
2. **Client**'ta **"KIR: client Relay verisini transport'a vermeyi unutsun"** kutusunu işaretle. Kodu yapıştır, **katıl**.
3. `JoinAllocationAsync` **başarılı** olur: Relay'de yer ayrıldı. Ama client `127.0.0.1:7777`'yi dener. Console: `[4.1] KIR: Relay verisi transport'a verilmedi...`
4. Panelde `Bağlanıyor... X sn` sayar, sonra bağlantı kopar. Orada dinleyen kimse yok: host Relay'de bekliyor, 7777'de değil.
5. Ders: Relay'e katılmak tek başına bir şey yapmaz. **Transport'a** Relay'i kullanmasını söylemek gerekir (`SetRelayServerData`). İki ayrı adım.
6. Shutdown, kutuyu kaldır, tekrar dene.

### Kır 2: Yanlış kod
1. **Client**'ta **"KIR: yanlış kodla katıl (XXXXXX)"**.
2. Panel: `KOD BULUNAMADI: 'XXXXXX'...`. Relay böyle bir oda tanımıyor (`RelayExceptionReason.JoinCodeNotFound`).
3. Aynısı host oyunu kapattıktan sonra eski kodla katılınca da olur. Kod, oda açık olduğu sürece geçerli.

## Kod turu
**`RelayPanel.cs`** (sahnedeki ConnectionPanel'in yerine, NetworkManager nesnesinde)
- `SignIn`: her pencereye ayrı profil (`Application.dataPath`'ten), `UnityServices.InitializeAsync`, `SignInAnonymouslyAsync`.
- `HostWithRelay`: `CreateAllocationAsync(3)` → `GetJoinCodeAsync` → `transport.SetRelayServerData(allocation.ToRelayServerData("dtls"))` → `StartHost`.
- `JoinWithRelay`: `JoinAllocationAsync(kod)` → `SetRelayServerData(join.ToRelayServerData("dtls"))` → `StartClient`. `JoinCodeNotFound` ayrı yakalanıyor.
- `async void` + `await`: internetten cevap beklenirken oyun donmasın diye. Cevap gelince kod kaldığı yerden devam eder.

## Tuzaklar
- `InitializeAsync` / giriş bitmeden Relay çağırmak: hata. Butonlar giriş bitene kadar kapalı.
- `SetRelayServerData`'yı unutmak (Kır 1).
- Allocation'ı alıp uzun süre `StartHost` dememek: Relay boş kalan odayı birkaç saniye içinde kapatır. Yer ayırtınca hemen başla.
- Host ile client'ın farklı protokol seçmesi (biri `dtls`, diğeri `udp`): bağlanamazlar. İkisi aynı olmalı.
- Multiplayer Play Mode'da profil vermemek: iki pencere **aynı** anonim hesapla girer. Gerçek oyunda her bilgisayar ayrı olduğu için sorun olmaz, ama testte karışıklık çıkarır.
- Relay ile **Server** (host'suz) başlatmak da mümkün ama o zaman sunucu da Relay'e bağlanan bir bilgisayardır. Gerçek "dedicated server" için 4.3.
- Paketi kurduktan sonra `Burst failed to compile the function pointer SendCallback` hatası: paket Burst'ü de yükseltti, Unity yeni Burst'ü editör **yeniden açılınca** yükler. Kod gelir (Relay çalışır) ama transport açılamaz. Çözüm: Unity'yi kapat aç.
- Relay ücretsiz değil, **kotalı**: aylık belli bir kullanımın üstü ücretli. Ders için kotanın çok altındasın.

## Önceki / Sonraki
[← 3.5 – Object Pooling](../../../Module03_Gameplay/3_5_Object_Pooling/Docs/README.tr.md) · Sonraki: [4.2 – Lobby / Sessions →](../../4_2_Sessions/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
