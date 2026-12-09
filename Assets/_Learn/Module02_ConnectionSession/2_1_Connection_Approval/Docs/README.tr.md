# 2.1 – Connection Approval (Oyuncuyu Kabul / Ret)

> **Modül 2 – Bağlantı ve Oturum** · Sahne: `Scenes/2_1_Connection_Approval.unity` · Scriptler: `Scripts/ApprovalGate.cs`, `Scripts/ApprovalPlayer.cs` · Prefab: `Prefabs/ApprovalPlayer.prefab`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Şimdiye kadar **Client**'a basan herkes içeri giriyordu ve oyuncusu prefab'ın durduğu yerde doğuyordu. Gerçek oyunda sunucu kapıda durur: "Şifren doğru mu? Yer var mı? İçeri alırsam nerede doğacaksın?" Bu derste sunucuya **kapı görevlisi** koyacaksın.

## Başlamadan önce
- [1.1 – NetworkManager](../../../Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/README.tr.md): bağlantı olayları, `DisconnectReason`.
- [1.4 – Sahiplik Bayrakları](../../../Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.tr.md): oyuncu prefab'ı ve hareket.

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **Connection Approval** (NetworkManager kutusu) | Açıksa NGO her yeni client'ı içeri almadan önce senin koduna sorar. |
| **ConnectionApprovalCallback** | Sorulan metot. **Sadece sunucuda** çalışır. Sadece bir tane atanabilir (`=`). |
| **ConnectionData** (`NetworkConfig.ConnectionData`) | Client'ın bağlanırken gönderdiği `byte[]`. **Bağlanmadan önce** ayarlanır. Bu derste şifre. |
| **request.Payload** | Sunucuda, client'ın gönderdiği o `byte[]`. |
| **request.ClientNetworkId** | Kapıdaki client'ın id'si. |
| **response.Approved** | `true` = içeri gel, `false` = git. Varsayılan `false`. |
| **response.Reason** | Ret sebebi. Client'a gider, orada `NetworkManager.DisconnectReason` ile okunur. |
| **response.CreatePlayerObject** | Oyuncu prefab'ı yaratılsın mı? Varsayılan `false`! |
| **response.Position / Rotation** | Oyuncunun doğacağı yer. `null` kalırsa prefab'ın kendi değeri. |
| **response.Pending** | "Henüz karar vermedim, sonra cevap vereceğim." Sonra mutlaka `false` yapılmalı. |

### Akış
```
Client:  ConnectionData = "1234" (şifre)  →  StartClient()
         ↓ bağlantı isteği + ConnectionData
Sunucu:  ApprovalCheck(request, response)
           şifre doğru mu?  yer var mı?
           ✔ Approved = true, CreatePlayerObject = true, Position = doğma noktası
           ✘ Approved = false, Reason = "Yanlış şifre."
         ↓
Client:  ✔ OnClientConnected, oyuncu doğma noktasında
         ✘ OnClientDisconnect, reason='Yanlış şifre.'
```
Kilit nokta: karar **oyuncu yaratılmadan önce** verilir. Reddedilen client sahnede hiçbir şey görmez, hiçbir RPC gönderemez.

## Nasıl çalıştırılır
1. Sahneyi aç. NetworkManager'ı seç: Inspector'da **Connection Approval** kutusu işaretli olmalı.
2. Play'e bas. Editörde **Host**, virtual player'da **Client**.
3. Sağ üstte "2.1 – Connection Approval" paneli var. Yerde dört renkli disk = dört doğma noktası.

### Deney 1: Doğru şifre, doğma noktası
Şifreye dokunmadan Host ve Client'a bas. Host'un küpü (mavi) 0 numaralı noktada, client'ınki (turuncu) 1 numaralı noktada doğar. Host panelinde "Son kararlar" listesi: `host (kendisi)` ve `client 1: KABUL`. Client Console'unda `[2.1] Player (owner 1) doğdu: pozisyon ...`.

### Deney 2: Yanlış şifre
Client'ta **Shutdown**. Client panelinde şifreyi `9999` yap, tekrar **Client**'a bas.
- Host panelinde: `client 2: RED (Yanlış şifre.)`
- Client Console'unda: `OnClientDisconnect ... reason='Yanlış şifre.'`
- Host'un sahnesinde yeni küp yok.

Not: Client id'si artık 2. NGO aynı id'yi tekrar kullanmaz.

### Deney 3: Sunucu dolu
Şifreyi `1234`'e geri al ama bağlanma. Host panelinde **Maks. oyuncu**'yu `1` yap (sadece host). Şimdi Client'a bas: `RED (Sunucu dolu (1/1).)`. Tekrar `2` yap, Client'a bas: girer.

### Deney 4: Host kendini de onaylıyor
Host'u başlattığında listenin ilk satırı `host (kendisi)`. Callback host için de çağrılır (id 0). Host'u reddedemezsin, NGO uyarı verip yine kabul eder. Bu yüzden kodda host'u direkt kabul ediyoruz.

## Kır
İki kır adımı var. Tuşlara **Host penceresinde** bas. Paneldeki satır "AÇIK" olur. Her denemeden önce Client'ta Shutdown yap.

**[1] CreatePlayerObject'i unut.** Aç, sonra Client'a bas.
- Host listesinde `KABUL (..., CreatePlayerObject = FALSE)`.
- Client bağlanır (ConnectionPanel'de Role: Client), ama **hiçbir sahnede yeni küp yok**.
- Ders: `response` boş başlar. `Approved = true` yazıp `CreatePlayerObject = true` yazmayı unutmak çok yaygın bir hata. "Bağlandım ama oyuncum yok" diye görünür.

**[2] Cevap verme.** [1]'i kapat, [2]'yi aç, Client'a bas.
- Host listesinde `CEVAP YOK (Pending = true, hiç bitmeyecek)`.
- Client panelinde `Connecting... 1.0s, 2.0s, ...` sayar. ~10 sn sonra client vazgeçer: `OnClientDisconnect elapsed=10.x`.
- Ders: `Pending = true` "sonra cevap vereceğim" demek. Hiç cevap vermezsen client `Client Connection Buffer Timeout` (NetworkManager'da, varsayılan 10 sn) kadar bekler ve düşer.

## Kod turu
**`ApprovalGate.cs`** (sahnedeki NetworkManager objesinde, düz MonoBehaviour)
- `Start`: `nm.ConnectionApprovalCallback = ApprovalCheck;` Sunucu başlamadan önce kayıt.
- `OnGUI` (ağ kapalıyken): şifre kutusu. Yazdığın şey `nm.NetworkConfig.ConnectionData`'ya `byte[]` olarak konur.
- `ApprovalCheck` (sunucuda): host → kabul. Sonra sırayla: payload boyutu, şifre, oyuncu sayısı. Hepsi geçerse `Approve`.
- `Approve`: `Approved`, `CreatePlayerObject`, `Position`, `Rotation`. Doğma noktası = bağlı oyuncu sayısı.
- `Reject`: `Approved = false`, `Reason = "..."`.
- `Update`: [1] ve [2] kır tuşları (sadece sunucuda).

**`ApprovalPlayer.cs`** (oyuncu): renk + WASD. `OnNetworkSpawn`'da **pozisyon yazmıyor**, çünkü yeri sunucu seçti.

**Sahne:** NetworkManager (**Connection Approval açık**, Player Prefab = ApprovalPlayer) + `ConnectionPanel` + `ApprovalGate`. `SpawnPoints` altında dört nokta, her birinde renkli disk.

## Tuzaklar
- **Connection Approval** kutusu kapalıyken callback **hiç çağrılmaz**, herkes girer. (NGO Console'a bir uyarı yazar.)
- Kutu, host ve client'ta **aynı** olmalı. Ayar ağ ayarlarının parmak izine (config hash) girer, farklıysa client `NetworkConfig mismatch` ile atılır.
- `ConnectionData`'yı `StartClient()`'tan **sonra** ayarlamak: işe yaramaz, veri çoktan gitti.
- `CreatePlayerObject`'i unutmak (Kır [1]).
- `Pending = true` yapıp cevabı bitirmemek (Kır [2]).
- Payload'a güvenmek: onu client gönderiyor, her şey olabilir. Boyutunu kontrol et, düzgün okunamazsa reddet.
- Şifreyi ConnectionData ile göndermek **güvenli değil**, sadece öğrenmek için. Gerçek oyunda giriş Unity Authentication gibi bir servisle yapılır (Modül 4).
- Oyuncu script'inde `OnNetworkSpawn`'da pozisyon yazmak, sunucunun seçtiği doğma noktasını ezer.

## Önceki / Sonraki
[← 1.8 – Sahiplik Değiştirme](../../../Module01_NGOBasics/1_8_Ownership_Change/Docs/README.tr.md) · Sonraki: [2.2 – Bağlantı kopması →](../../2_2_Disconnect_Reconnect/Docs/README.tr.md) · [Tüm dersler](../../../README.tr.md)
