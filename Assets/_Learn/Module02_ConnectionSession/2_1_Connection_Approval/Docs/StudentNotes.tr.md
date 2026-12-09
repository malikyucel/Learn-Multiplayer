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

## "ApprovalGate.cs'deki 4 metodu tam olarak açıklar mısın?"

Dört metot birbirine iş devrediyor:
```
NGO ──çağırır──> ApprovalCheck ──karar verir──> Approve  ──┐
                                            └─> Reject   ──┴─> Record (kaydet)
```
`ApprovalCheck` **karar verir**. `Approve` ve `Reject` kararı **cevap kâğıdına yazar**. `Record` kararı **ekrana ve Console'a yazar**.

### 1) `ApprovalCheck(request, response)`: karar veren
NGO'nun çağırdığı tek metot bu. Parametrelerin tipini NGO belirler, sen değiştiremezsin.

| Satır | Ne demek? |
|---|---|
| `ulong clientId = request.ClientNetworkId;` | Kapıdaki kişinin numarasını bir değişkene al. `ulong` = negatif olamayan büyük tam sayı (NGO id'leri hep bu tip). |
| `if (clientId == NetworkManager.ServerClientId)` | `ServerClientId` = 0. Gelen host'un kendisi mi? Öyleyse direkt `Approve` ve `return`. |
| `if (breakNoAnswer) { response.Pending = true; ... return; }` | Sadece Kır [2] açıkken. "Sonra cevap vereceğim" deyip hiç vermiyor. |
| `byte[] payload = request.Payload ?? new byte[0];` | Client'ın gönderdiği ham veri. `??` = "soldaki null ise sağdakini kullan". Boş gelirse çökmesin diye. |
| `if (payload.Length > MaxPayloadBytes)` | 64 bayttan büyükse reddet. Client'a güvenmiyoruz, kocaman veri göndermesin. |
| `string password = Encoding.UTF8.GetString(payload);` | Baytları tekrar yazıya çevir. Client'ta tam tersi yapılmıştı: `GetBytes("1234")`. |
| `if (password != serverPassword)` | Şifre tutmuyorsa `Reject("Yanlış şifre.")`. |
| `if (nm.ConnectedClientsIds.Count >= maxPlayers)` | Şu an içeride kaç kişi var? Limit doluysa `Reject("Sunucu dolu")`. |
| `Approve(response, clientId, ...)` | Hiçbir `if` takılmadıysa buraya gelinir: kabul. |

**`return` neden her yerde?** `return` = "metot burada bitti". Şifre yanlışsa `Reject` çağrılır ve `return` ile çıkılır. Yoksa kod aşağı inmeye devam eder ve en alttaki `Approve` da çalışır. Yani aynı client hem reddedilir hem kabul edilir. Bu yazım şekline **erken çıkış** denir: her kontrol "sorun varsa çık" der, en alta sadece temiz olanlar ulaşır.

### 2) `Approve(response, clientId, note)`: kabulü yazan
| Satır | Ne demek? |
|---|---|
| `response.Approved = true;` | "İçeri girebilir." |
| `response.CreatePlayerObject = !breakForgetPlayer;` | "Oyuncu küpünü yarat." `!` = tersi: Kır [1] kapalıysa `true`, açıksa `false`. |
| `int index = nm.ConnectedClientsIds.Count % spawnPoints.Length;` | Hangi doğma noktası? `%` = bölümden kalan. Kalan hep 0–3 arasında çıkar, dizinin dışına taşmaz. |
| `response.Position = spawnPoints[index].position;` | Oyuncu bu noktada doğsun. |
| `response.Rotation = spawnPoints[index].rotation;` | Bu yöne baksın (noktalar ortaya bakacak şekilde döndürüldü). |
| `note += ...` | `+=` yazının sonuna ekler. Sadece log için. |
| `Record(...)` | Kararı kaydet. |

`index` örnekleri (4 nokta varken):

| İçerideki kişi sayısı | Hesap | Doğma noktası |
|---|---|---|
| 0 (host geliyor) | 0 % 4 | 0 |
| 1 (ilk client geliyor) | 1 % 4 | 1 |
| 4 | 4 % 4 | 0 (başa döner) |

`Position` ve `Rotation` neden `null` olabiliyor? Tipleri `Vector3?` ve `Quaternion?`. Sondaki `?` "boş da olabilir" demek. Boş bırakırsan NGO prefab'ın kendi pozisyonunu kullanır.

### 3) `Reject(response, clientId, reason)`: reddi yazan
| Satır | Ne demek? |
|---|---|
| `response.Approved = false;` | "Giremez." (Zaten varsayılan `false`, ama açıkça yazmak okunurluğu artırır.) |
| `response.Reason = reason;` | Sebebi yaz. NGO bunu client'a gönderir, client'ta `NetworkManager.DisconnectReason` olur. ConnectionPanel onu `reason='...'` diye Console'a basıyor. |
| `Record(...)` | Kaydet. |

`CreatePlayerObject` ve `Position` burada yazılmıyor, çünkü reddedilen kişiye oyuncu yaratılmaz.

### 4) `Record(line)`: kaydeden
NGO'yla ilgisi yok, sadece gözlem için.

| Satır | Ne demek? |
|---|---|
| `Debug.Log($"[2.1 Kapı] {line}");` | Console'a yaz. `$"...{x}..."` = süslü parantezin içindeki değeri yazının içine koy. |
| `decisions.Add(line);` | Paneldeki listeye ekle. |
| `if (decisions.Count > 6) decisions.RemoveAt(0);` | 6'dan fazlaysa en eskisini (0. sıradaki) sil. Panel taşmasın. |

### Bir örnekle baştan sona
**Client 1, şifre "1234":** host değil → Kır [2] kapalı → payload 4 bayt, sorun yok → şifre `"1234"`, doğru → içeride 1 kişi var (host), limit 2, yer var → `Approve`: `Approved = true`, oyuncu yaratılsın, index = 1 % 4 = 1 → `Record("client 1: KABUL (şifre='1234', doğma noktası 1)")`. Metot biter, NGO kâğıdı okur ve küpü 1 numaralı noktada yaratır.

**Client 2, şifre "9999":** host değil → Kır [2] kapalı → payload sorun yok → şifre `"9999"`, yanlış → `Reject("Yanlış şifre.")` → `return`. Aşağıdaki kontrollere hiç inilmez. NGO kâğıdı okur, sebebi client'a gönderir ve bağlantıyı keser.

## "Çıkıp tekrar client olarak girdim, iki kişiyiz ama beni 3. oyuncunun yerine koyuyor. Neden?"

### Sebep: NGO bir id'yi asla tekrar kullanmaz
| Olay | Client id |
|---|---|
| Host başladı | 0 |
| Client ilk kez girdi | 1 |
| Client çıktı (Shutdown) | 1 artık boş |
| Client **tekrar** girdi | **2** (1 değil!) |

Sunucu açık kaldığı sürece sayaç hep artar. Boş kalan 1'i geri vermez. Böylece "1 numara bir şey yaptı" dediğinde eski oyuncuyla yeni oyuncu karışmaz.

### Önceki derslerde neden "3. yere" gidiyordun?
1.4 – 1.8'deki oyuncu scriptleri pozisyonu **id'den** hesaplıyordu:
```csharp
transform.position = new Vector3(OwnerClientId * 2f - 1f, 0.5f, 0f);
```
| id | x |
|---|---|
| 0 | -1 |
| 1 | 1 |
| 2 | **3** ← tekrar girince buraya |

Yani yer "kaç kişi var?" sorusuna göre değil, "kaç numaralısın?" sorusuna göre seçiliyordu. İki kişi olsanız bile numaran 2 olduğu için 3. oyuncunun yerine gittin.

### 2.1'de ne değişti?
Doğma noktasını artık sunucu, **içerideki kişi sayısına** göre seçiyor:
```csharp
int index = nm.ConnectedClientsIds.Count % spawnPoints.Length;
```
Tekrar girdiğinde içeride sadece host var (sayı 1), yani **1 numaralı nokta (turuncu disk)**. Ama küpün **yeşil** olur, çünkü renk hâlâ id'den geliyor (`Palette[OwnerClientId]`, 2 = yeşil). Yeşil küp turuncu diskin üstünde = her şey doğru.

### Yine de yeşil diske (2. nokta) düşersen
O zaman sunucu senin çıktığını **henüz fark etmemiş** demektir: sayı hâlâ 2. Shutdown'a basınca ya da Play'i durdurunca client sunucuya "gidiyorum" der (NGO kapanırken bunu kendisi yapar), sunucu hemen anlar. Ama client **çökerse** ya da **interneti giderse** "gidiyorum" diyemez. Sunucu ancak bir süre hiç ses duymayınca anlar (UnityTransport'ta **Disconnect Timeout**, varsayılan 30 sn). O sürede tekrar girersen sunucu iki client sayar. Ayrıntısı [2.2 – Bağlantı Kopması](../../2_2_Disconnect_Reconnect/Docs/README.tr.md) dersinde.

### Ders
- Bir şeyi **id'ye** bağlama (pozisyon, takım, sıra). id bir numaratördür, "kaçıncı oyuncu" değildir.
- Daha da sağlam yol: "kaçıncı?" diye saymak yerine **boş noktayı aramak**. Sayıya göre seçince, ortadaki biri çıkarsa iki kişi aynı noktaya düşebilir.
