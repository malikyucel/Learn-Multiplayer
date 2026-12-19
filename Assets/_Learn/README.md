# Multiplayer Learning Path (Netcode for GameObjects)

> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)

Step-by-step multiplayer with Unity 6 + Netcode for GameObjects (NGO) 2.14. Each lesson has its own scene, scripts and README covering: goal, key ideas, how to run, experiments, a **Break it** step, and pitfalls.

**How to study:** open lessons in order → open the scene → Play → **Host** in the editor, **Client** in a Multiplayer Play Mode virtual player → do the README's experiments and Break it step.

**Student notes:** each lesson's `Docs/StudentNotes.tr.md` holds the questions asked during the lesson and their answers (in Turkish). Open them from the "Notes" column below.

> **Note:** I'm still learning too. The lessons were made with the help of Claude, and I tested each one myself. If you spot a mistake, please open an Issue and I'll fix it.

## Status
✅ done · ⏳ next · 📋 planned (may change)

### Module 1 – NGO Basics
| # | Lesson | Status | Notes |
|---|---|---|---|
| 1.1 | [NetworkManager & Start Modes](Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/README.md) | ✅ | [Notes](Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/StudentNotes.tr.md) |
| 1.3 | [NetworkObject & Lifecycle](Module01_NGOBasics/1_3_NetworkObject_Lifecycle/Docs/README.md) | ✅ | [Notes](Module01_NGOBasics/1_3_NetworkObject_Lifecycle/Docs/StudentNotes.tr.md) |
| 1.4 | [Ownership Flags & Player Movement](Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.md) | ✅ | [Notes](Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/StudentNotes.tr.md) |
| 1.5 | [NetworkVariable](Module01_NGOBasics/1_5_NetworkVariable/Docs/README.md) | ✅ | [Notes](Module01_NGOBasics/1_5_NetworkVariable/Docs/StudentNotes.tr.md) |
| 1.6 | [RPC](Module01_NGOBasics/1_6_RPC/Docs/README.md) | ✅ | [Notes](Module01_NGOBasics/1_6_RPC/Docs/StudentNotes.tr.md) |
| 1.7 | [Spawn & Despawn](Module01_NGOBasics/1_7_Spawn_Despawn/Docs/README.md) | ✅ | [Notes](Module01_NGOBasics/1_7_Spawn_Despawn/Docs/StudentNotes.tr.md) |
| 1.8 | [Changing Ownership (pick up & drop)](Module01_NGOBasics/1_8_Ownership_Change/Docs/README.md) | ✅ | [Notes](Module01_NGOBasics/1_8_Ownership_Change/Docs/StudentNotes.tr.md) |

(Number 1.2 was skipped; no lesson is missing.)

### Module 2 – Connection & Session
| # | Lesson | Status | Notes |
|---|---|---|---|
| 2.1 | [Connection Approval: accept/reject players, choose spawn points](Module02_ConnectionSession/2_1_Connection_Approval/Docs/README.md) | ✅ | [Notes](Module02_ConnectionSession/2_1_Connection_Approval/Docs/StudentNotes.tr.md) |
| 2.2 | [Disconnects: reasons, timeouts, reconnecting](Module02_ConnectionSession/2_2_Disconnect_Reconnect/Docs/README.md) | ✅ | [Notes](Module02_ConnectionSession/2_2_Disconnect_Reconnect/Docs/StudentNotes.tr.md) |
| 2.3 | [Networked scene management (NetworkSceneManager)](Module02_ConnectionSession/2_3_Network_Scenes/Docs/README.md) | ✅ | [Notes](Module02_ConnectionSession/2_3_Network_Scenes/Docs/StudentNotes.tr.md) |
| 2.4 | [Player names: your own data types with `FixedString` and `INetworkSerializable`](Module02_ConnectionSession/2_4_Player_Names/Docs/README.md) | ✅ | [Notes](Module02_ConnectionSession/2_4_Player_Names/Docs/StudentNotes.tr.md) |
| 2.5 | [NetworkList: a scoreboard](Module02_ConnectionSession/2_5_NetworkList_Scoreboard/Docs/README.md) | ✅ | [Notes](Module02_ConnectionSession/2_5_NetworkList_Scoreboard/Docs/StudentNotes.tr.md) |

### Module 3 – Gameplay
| # | Lesson | Status | Notes |
|---|---|---|---|
| 3.1 | [Server-authoritative movement (sending input via RPC)](Module03_Gameplay/3_1_Server_Authoritative_Movement/Docs/README.md) | ✅ | [Notes](Module03_Gameplay/3_1_Server_Authoritative_Movement/Docs/StudentNotes.tr.md) |
| 3.2 | [Latency and prediction (client prediction / anticipation)](Module03_Gameplay/3_2_Latency_Prediction/Docs/README.md) + 3.2b AnticipatedNetworkTransform and interpolation | ✅ | [Notes](Module03_Gameplay/3_2_Latency_Prediction/Docs/StudentNotes.tr.md) |
| 3.3 | [NetworkAnimator](Module03_Gameplay/3_3_NetworkAnimator/Docs/README.md) | ✅ | [Notes](Module03_Gameplay/3_3_NetworkAnimator/Docs/StudentNotes.tr.md) |
| 3.4 | [Physics: NetworkRigidbody](Module03_Gameplay/3_4_NetworkRigidbody/Docs/README.md) | ✅ | [Notes](Module03_Gameplay/3_4_NetworkRigidbody/Docs/StudentNotes.tr.md) |
| 3.5 | [Object pooling (lots of bullets)](Module03_Gameplay/3_5_Object_Pooling/Docs/README.md) | ✅ | [Notes](Module03_Gameplay/3_5_Object_Pooling/Docs/StudentNotes.tr.md) |

### Module 4 – Playing Over the Internet (Unity Gaming Services)
| # | Lesson | Status | Notes |
|---|---|---|---|
| 4.1 | [Relay: connect over the internet without opening ports](Module04_UGS/4_1_Relay/Docs/README.md) | ✅ | [Notes](Module04_UGS/4_1_Relay/Docs/StudentNotes.tr.md) |
| 4.2 | [Lobby / Sessions: create and join rooms](Module04_UGS/4_2_Sessions/Docs/README.md) | ✅ | [Notes](Module04_UGS/4_2_Sessions/Docs/StudentNotes.tr.md) |
| 4.3 | [Dedicated server build](Module04_UGS/4_3_Dedicated_Server/Docs/README.md) | ✅ | [Notes](Module04_UGS/4_3_Dedicated_Server/Docs/StudentNotes.tr.md) |
