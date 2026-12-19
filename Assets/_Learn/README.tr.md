# Multiplayer Öğrenme Yolu (Netcode for GameObjects)

> 🇬🇧 English: [README.md](README.md)

Unity 6 + Netcode for GameObjects (NGO) 2.14 ile adım adım multiplayer. Her dersin kendi sahnesi, scriptleri ve README'si var. README'lerde: amaç, temel fikirler, nasıl çalıştırılır, deneyler, **Kır** adımı ve tuzaklar.

**Nasıl çalışılır:** Dersi sırayla aç → sahneyi aç → Play → editörde **Host**, Multiplayer Play Mode'daki virtual player'da **Client** → README'deki deneyleri ve Kır adımını yap.

**Öğrenci notları:** Her dersin `Docs/StudentNotes.tr.md` dosyasında, ders sırasında sorulan sorular ve cevapları var. Aşağıdaki tabloda "Notlar" sütunundan açabilirsin.

> **Not:** Ben de yeni öğreniyorum. Dersler Claude yardımıyla hazırlandı ve her birini kendim test ettim. Hata görürseniz bir Issue açarak bildirirseniz düzeltirim.

## Durum
✅ bitti · ⏳ sıradaki · 📋 plan (değişebilir)

### Modül 1 – NGO Temelleri
| # | Ders | Durum | Notlar |
|---|---|---|---|
| 1.1 | [NetworkManager ve Başlatma Modları](Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/README.tr.md) | ✅ | [Notlar](Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/StudentNotes.tr.md) |
| 1.3 | [NetworkObject ve Yaşam Döngüsü](Module01_NGOBasics/1_3_NetworkObject_Lifecycle/Docs/README.tr.md) | ✅ | [Notlar](Module01_NGOBasics/1_3_NetworkObject_Lifecycle/Docs/StudentNotes.tr.md) |
| 1.4 | [Sahiplik Bayrakları ve Oyuncu Hareketi](Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.tr.md) | ✅ | [Notlar](Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/StudentNotes.tr.md) |
| 1.5 | [NetworkVariable](Module01_NGOBasics/1_5_NetworkVariable/Docs/README.tr.md) | ✅ | [Notlar](Module01_NGOBasics/1_5_NetworkVariable/Docs/StudentNotes.tr.md) |
| 1.6 | [RPC](Module01_NGOBasics/1_6_RPC/Docs/README.tr.md) | ✅ | [Notlar](Module01_NGOBasics/1_6_RPC/Docs/StudentNotes.tr.md) |
| 1.7 | [Spawn ve Despawn](Module01_NGOBasics/1_7_Spawn_Despawn/Docs/README.tr.md) | ✅ | [Notlar](Module01_NGOBasics/1_7_Spawn_Despawn/Docs/StudentNotes.tr.md) |
| 1.8 | [Sahiplik Değiştirme (eşya alıp bırakmak)](Module01_NGOBasics/1_8_Ownership_Change/Docs/README.tr.md) | ✅ | [Notlar](Module01_NGOBasics/1_8_Ownership_Change/Docs/StudentNotes.tr.md) |

(1.2 numarası atlandı, eksik bir ders yok.)

### Modül 2 – Bağlantı ve Oturum
| # | Ders | Durum | Notlar |
|---|---|---|---|
| 2.1 | [Connection Approval: oyuncuyu kabul/ret, doğma noktası seçmek](Module02_ConnectionSession/2_1_Connection_Approval/Docs/README.tr.md) | ✅ | [Notlar](Module02_ConnectionSession/2_1_Connection_Approval/Docs/StudentNotes.tr.md) |
| 2.2 | [Bağlantı kopması: disconnect sebebi, zaman aşımı, yeniden bağlanma](Module02_ConnectionSession/2_2_Disconnect_Reconnect/Docs/README.tr.md) | ✅ | [Notlar](Module02_ConnectionSession/2_2_Disconnect_Reconnect/Docs/StudentNotes.tr.md) |
| 2.3 | [Ağ üzerinden sahne yönetimi (NetworkSceneManager)](Module02_ConnectionSession/2_3_Network_Scenes/Docs/README.tr.md) | ✅ | [Notlar](Module02_ConnectionSession/2_3_Network_Scenes/Docs/StudentNotes.tr.md) |
| 2.4 | [Oyuncu adı: `FixedString` ve `INetworkSerializable` ile kendi veri tiplerin](Module02_ConnectionSession/2_4_Player_Names/Docs/README.tr.md) | ✅ | [Notlar](Module02_ConnectionSession/2_4_Player_Names/Docs/StudentNotes.tr.md) |
| 2.5 | [NetworkList: skor tablosu](Module02_ConnectionSession/2_5_NetworkList_Scoreboard/Docs/README.tr.md) | ✅ | [Notlar](Module02_ConnectionSession/2_5_NetworkList_Scoreboard/Docs/StudentNotes.tr.md) |

### Modül 3 – Oynanış
| # | Ders | Durum | Notlar |
|---|---|---|---|
| 3.1 | [Sunucu yetkili hareket (input'u RPC ile göndermek)](Module03_Gameplay/3_1_Server_Authoritative_Movement/Docs/README.tr.md) | ✅ | [Notlar](Module03_Gameplay/3_1_Server_Authoritative_Movement/Docs/StudentNotes.tr.md) |
| 3.2 | [Gecikme ve tahmin (client prediction / anticipation)](Module03_Gameplay/3_2_Latency_Prediction/Docs/README.tr.md) + 3.2b AnticipatedNetworkTransform ve interpolation | ✅ | [Notlar](Module03_Gameplay/3_2_Latency_Prediction/Docs/StudentNotes.tr.md) |
| 3.3 | [NetworkAnimator](Module03_Gameplay/3_3_NetworkAnimator/Docs/README.tr.md) | ✅ | [Notlar](Module03_Gameplay/3_3_NetworkAnimator/Docs/StudentNotes.tr.md) |
| 3.4 | [Fizik: NetworkRigidbody](Module03_Gameplay/3_4_NetworkRigidbody/Docs/README.tr.md) | ✅ | [Notlar](Module03_Gameplay/3_4_NetworkRigidbody/Docs/StudentNotes.tr.md) |
| 3.5 | [Object pooling (çok sayıda mermi)](Module03_Gameplay/3_5_Object_Pooling/Docs/README.tr.md) | ✅ | [Notlar](Module03_Gameplay/3_5_Object_Pooling/Docs/StudentNotes.tr.md) |

### Modül 4 – İnternet Üzerinden Oynamak (Unity Gaming Services)
| # | Ders | Durum | Notlar |
|---|---|---|---|
| 4.1 | [Relay: port açmadan internetten bağlanmak](Module04_UGS/4_1_Relay/Docs/README.tr.md) | ✅ | [Notlar](Module04_UGS/4_1_Relay/Docs/StudentNotes.tr.md) |
| 4.2 | [Lobby / Sessions: oda kurmak ve katılmak](Module04_UGS/4_2_Sessions/Docs/README.tr.md) | ✅ | [Notlar](Module04_UGS/4_2_Sessions/Docs/StudentNotes.tr.md) |
| 4.3 | [Dedicated server build](Module04_UGS/4_3_Dedicated_Server/Docs/README.tr.md) | ✅ | [Notlar](Module04_UGS/4_3_Dedicated_Server/Docs/StudentNotes.tr.md) |
