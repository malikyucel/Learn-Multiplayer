# 2.1 – Connection Approval: Notlar

[Ders](README.tr.md) · [Tüm dersler](../../../README.tr.md)

## "Approval içindeki metotları anlamakta zorlanıyorum"

### Önce büyük resim: bir kapı görevlisi
`ApprovalGate`'i bir **kapı görevlisi** gibi düşün. NGO ona her yeni misafir için iki kâğıt verir:

| Kâğıt | Kim doldurur? | İçinde ne var? |
|---|---|---|
| `request` (istek) | NGO + client | **Kim geldi?** (`ClientNetworkId`) ve **elinde ne getirdi?** (`Payload` = şifre) |
| `response` (cevap) | **Sen** | Girsin mi? (`Approved`), oyuncusu olsun mu? (`CreatePlayerObject`), nerede doğsun? (`Position`), neden giremez? (`Reason`) |

Sen `response` kâğıdını doldurursun. Metot bitince NGO kâğıdı okur ve ona göre davranır. Metot hiçbir şey `return` etmiyor, çünkü cevap kâğıdın üstünde.

### Metotlar tek tek
| Metot | Kim çağırır? | Ne zaman? | Ne yapar? |
|---|---|---|---|
| `Start` | Unity | Sahne açılınca | NGO'ya "kapıya biri gelince **beni ara**" der: `ConnectionApprovalCallback = ApprovalCheck` |
| `ApprovalCheck` | **NGO** (sen değil!) | Her client bağlanmak istediğinde, sunucuda | Kontrolleri yapar, sonra `Approve` ya da `Reject` çağırır |
| `Approve` | `ApprovalCheck` | Kontroller geçince | Cevap kâğıdına "gir, oyuncun olsun, şurada doğ" yazar |
| `Reject` | `ApprovalCheck` | Bir kontrol takılınca | Cevap kâğıdına "giremezsin, sebebi şu" yazar |
| `Record` | `Approve` / `Reject` | Her karar | Kararı Console'a ve paneldeki listeye yazar |
| `Update` | Unity | Her kare | [1] ve [2] Kır tuşlarını dinler |
| `OnGUI` | Unity | Her kare | Paneli çizer, client'ta şifreyi `ConnectionData`'ya koyar |

Asıl iş **sadece `ApprovalCheck`'te**. `Approve`, `Reject` ve `Record` benim yazdığım yardımcı metotlar. Aynı satırları tekrar tekrar yazmamak için ayırdım, NGO'nun parçası değiller.

### "Callback" ne demek?
`ApprovalCheck`'i kodun hiçbir yerinde sen çağırmıyorsun. `Start`'ta NGO'ya **telefon numaranı bırakıyorsun**. Biri kapıya gelince NGO seni arıyor. Buna **callback** (geri çağırma) denir. 1.1'deki `OnClientConnectedCallback` da aynı fikir: "bir şey olunca beni ara".

### ApprovalCheck'in sırası
```
Gelen host mu?        → evet: Approve, bitti
Kır [2] açık mı?      → evet: Pending = true, cevap verme, bitti
Payload çok mu büyük? → evet: Reject("çok büyük")
Şifre yanlış mı?      → evet: Reject("Yanlış şifre.")
Yer yok mu?           → evet: Reject("Sunucu dolu")
Hepsi geçti           → Approve
```
Her `Reject`'ten sonra `return` var: ilk takılan kontrolde metot biter, aşağıya inmez.

## "Mobil oyuna girerken şifre vermiyorum, arkada otomatik doluyor. Bu nasıl oluyor?"

Doğru fark ettin. Oyunda da bir "şifre" gidiyor, ama onu **sen değil, oyun** dolduruyor. Bu "şifre"ye **token** (bilet) denir.

### Adım adım
1. **Oyunu ilk açtığında** oyun seni arka planda bir giriş servisine kaydeder: Google Play Games, Game Center ya da Unity Authentication'ın **anonim giriş**i. Ekranda hiçbir şey görmezsin.
2. Servis sana bir **oyuncu kimliği** (Player ID) ve süreli bir **token** verir. Oyun bunu telefonda saklar.
3. **Maça girerken** oyun bu token'ı kendisi `ConnectionData`'ya koyar. Bizim dersteki şifre kutusunun yerine kod geçer:
   ```csharp
   // Client, Connect'e basmadan önce (otomatik, oyuncu bir şey yazmaz):
   string token = AuthenticationService.Instance.AccessToken;
   nm.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(token);
   ```
4. **Sunucu**, `ApprovalCheck`'te token'ı alır ve giriş servisine sorar: "Bu bilet gerçek mi? Kimin?"
5. Cevap gelince kabul ya da ret.

### Bizim dersle karşılaştırma
| | Bizim ders | Mobil oyun |
|---|---|---|
| Ne gidiyor? | Şifre (`"1234"`) | Token (uzun, tahmin edilemez bir metin) |
| Kim yazıyor? | Oyuncu, kutuya | Oyun, kendisi |
| Sunucu nasıl kontrol ediyor? | `password == "1234"` | Giriş servisine soruyor |
| Kontrol ne kadar sürer? | Hemen | Biraz sürer (internetten cevap bekler) |

### Pending burada işe yarıyor
Sunucu servise sorup cevabı beklerken `ApprovalCheck` hemen bitmek zorunda. İşte bu yüzden `response.Pending = true` var: "Kararımı sonra vereceğim." Cevap gelince `Approved`'u doldurup `Pending = false` yaparsın. Kır [2]'de gördüğün şey, bu cevabın **hiç gelmemesi**ydi: client 10 sn bekleyip düştü.

### Gerçek oyunlarda sunucu başka neye bakar?
- Oyun **sürümü** aynı mı? (eski sürümle girilmesin)
- Oyuncu **yasaklı** mı?
- Oda dolu mu? (bizim "Sunucu dolu" kontrolü)
- Bu oyuncu **bu maça** atanmış mı? (eşleştirme sistemi bir bilet verir)

Bunların hepsi aynı yerde, `ApprovalCheck`'te yapılır. Giriş servisi ve eşleştirme Modül 4'ün konusu (Relay, Lobby/Sessions).
