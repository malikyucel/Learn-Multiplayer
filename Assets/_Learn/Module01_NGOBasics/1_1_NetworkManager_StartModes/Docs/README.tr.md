# 1.1 – NetworkManager ve Başlatma Modları

> **Modül 1 – NGO Temelleri** · Sahne: `Scenes/1_1_NetworkManager_StartModes.unity` · Script: `_Shared/Scripts/ConnectionPanel.cs`
> 🇬🇧 English: [README.md](README.md)
> 📝 Öğrenci notları: [StudentNotes.tr.md](StudentNotes.tr.md)

## Bu dersin amacı
Netcode for GameObjects (NGO) ile bir ağ oturumu başlatmak ve Host, Server ya da Client'a basınca **gerçekte ne olduğunu görmek**.

## Başlamadan önce
- Temel Unity + C# bilgisi.
- Client-server fikri ve "host = tek oyunda hem sunucu hem oyuncu" kavramı (genel multiplayer bilgisi).

## Temel fikirler
| Terim | Tek cümleyle |
|---|---|
| **NetworkManager** | Sahnedeki tek "ağ patronu" (`NetworkManager.Singleton`). Oturumu başlatır/kapatır, bağlı client'ları takip eder, ağ tick'ini sayar. |
| **Transport (UnityTransport)** | "Postacı": mesajları UDP paketine çevirip `IP:port` adresine taşır. `NetworkManager → Network Transport` alanına atanır. Oyun kodunu değiştirmeden başka bir postacıyla (ör. ileride Relay) değiştirilebilir. |
| **StartHost()** | Aynı süreçte **hem** sunucu **hem** oyuncu. Host'un kendi client'ı ağa hiç çıkmaz ve her zaman **client id 0** olur. |
| **StartServer()** | Sadece sunucu. Oyuncu yok, ekran gerekmez (dedicated server). |
| **StartClient()** | Sadece oyuncu. `Adres:Port` kapısını çalar (varsayılan `127.0.0.1:7777`). |
| **Shutdown()** | Oturumu kapatır. |

### Altın kural: dönüş değerine güvenme, olayları dinle
`StartClient()` metodunun `true` dönmesi **"deneme başladı"** demektir, "bağlandım" değil. Gerçek sonuç olaylarla (callback) gelir:

- `OnServerStarted`: sunucu dinlemeye başladı
- `OnClientConnectedCallback(clientId)`: sunucu **her** client'ı duyar, client **sadece kendini** duyar
- `OnClientDisconnectCallback(clientId)`: biri ayrıldı ya da bağlanamadı; sebebi `NetworkManager.DisconnectReason` ile okunur

### Loglarda göreceğin sıra
| Host | Client |
|---|---|
| `OnServerStarted` → `OnClientConnected(0)` → `StartHost() returned True` | `StartClient() returned True` → *(ağda gidiş-dönüş)* → `OnClientConnected(1)` |

Host'ta olaylar, `StartHost()` daha geri dönmeden aynı karede tetiklenir. Sebebi host'un client'ının sunucuya içeriden bağlanması.

### İşe yarayan bayraklar
`IsServer`, `IsHost`, `IsClient` (Start çağrıldığı an true olur), `IsConnectedClient` (gerçekten bağlanınca true olur). Son ikisinin arasındaki boşluk **"Bağlanıyor…"** durumudur. `ConnectedClientsIds` sadece sunucuda geçerlidir.

## Nasıl çalıştırılır
1. Sahneyi aç ve Play'e bas.
2. Sol üstteki paneli kullan: **Host / Server / Client / Shutdown**.
3. İki oyuncu için `Window → Multiplayer → Multiplayer Play Mode` menüsünü açıp bir virtual player etkinleştir. Editörde Host, virtual player'da Client başlat.

## Kod turu (`ConnectionPanel.cs`)
- `Start()`: üç olaya abone olur. `OnDestroy()` aboneliği bırakır.
- `StartAs(...)`: Start metodunu çağırır ve dönüş değerini loglar.
- `OnGUI()`: rolü, `LocalClientId` değerini, "Connecting…" sayacını ve bağlı client sayısını gösterir.
- Sınıf düz bir `MonoBehaviour`: ağı *başlatan* kod kendisi bir ağ nesnesi değildir.

## Kır
- **Sunucu yokken client:** Exception gelmez. UnityTransport `MaxConnectAttempts` (60) × `ConnectTimeoutMS` (1000 ms) ≈ **60 sn** dener, sonra `OnClientDisconnect` tetiklenir.
- **Client bağlıyken host'u kapat:** Client'a "host shutting down" benzeri bir sebeple disconnect gelir.

## Tuzaklar
- Varsayılan timeout'u değiştirmemek: oyuncu bir dakika boyunca boş ekrana bakar. Kısalt:
  ```csharp
  transport.ConnectTimeoutMS = 1000;
  transport.MaxConnectAttempts = 5; // ~5 sn
  ```
- NetworkManager'a transport atamayı unutmak.

## Sonraki ders
[1.3 – NetworkObject ve Yaşam Döngüsü](../../1_3_NetworkObject_Lifecycle/Docs/README.tr.md)
