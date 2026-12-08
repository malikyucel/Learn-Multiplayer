# Multiplayer Learning Path (Netcode for GameObjects)

> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)

Step-by-step multiplayer with Unity 6 + Netcode for GameObjects (NGO) 2.14. Each lesson has its own scene, scripts and README covering: goal, key ideas, how to run, experiments, a **Break it** step, and pitfalls.

**How to study:** open lessons in order → open the scene → Play → **Host** in the editor, **Client** in a Multiplayer Play Mode virtual player → do the README's experiments and Break it step.

## Status
✅ done · ⏳ next · 📋 planned (may change)

### Module 1 – NGO Basics
| # | Lesson | Status |
|---|---|---|
| 1.1 | [NetworkManager & Start Modes](Module01_NGOBasics/1_1_NetworkManager_StartModes/README.md) | ✅ |
| 1.3 | [NetworkObject & Lifecycle](Module01_NGOBasics/1_3_NetworkObject_Lifecycle/README.md) | ✅ |
| 1.4 | [Ownership Flags & Player Movement](Module01_NGOBasics/1_4_Ownership_PlayerMovement/README.md) | ✅ |
| 1.5 | [NetworkVariable](Module01_NGOBasics/1_5_NetworkVariable/README.md) | ✅ |
| 1.6 | [RPC](Module01_NGOBasics/1_6_RPC/README.md) | ✅ |
| 1.7 | [Spawn & Despawn](Module01_NGOBasics/1_7_Spawn_Despawn/README.md) | ✅ |
| 1.8 | [Changing Ownership (pick up & drop)](Module01_NGOBasics/1_8_Ownership_Change/README.md) | ✅ |

(Number 1.2 was skipped; no lesson is missing.)

### Module 2 – Connection & Session
| # | Lesson | Status |
|---|---|---|
| 2.1 | Connection Approval: accept/reject players, choose spawn points | ⏳ |
| 2.2 | Disconnects: reasons, timeouts, reconnecting | 📋 |
| 2.3 | Networked scene management (NetworkSceneManager) | 📋 |
| 2.4 | Player names: your own data types with `FixedString` and `INetworkSerializable` | 📋 |
| 2.5 | NetworkList: a scoreboard | 📋 |

### Module 3 – Gameplay
| # | Lesson | Status |
|---|---|---|
| 3.1 | Server-authoritative movement (sending input via RPC) | 📋 |
| 3.2 | Latency and prediction (client prediction / anticipation) | 📋 |
| 3.3 | NetworkAnimator | 📋 |
| 3.4 | Physics: NetworkRigidbody | 📋 |
| 3.5 | Object pooling (lots of bullets) | 📋 |

### Module 4 – Playing Over the Internet (Unity Gaming Services)
| # | Lesson | Status |
|---|---|---|
| 4.1 | Relay: connect over the internet without opening ports | 📋 |
| 4.2 | Lobby / Sessions: create and join rooms | 📋 |
| 4.3 | Dedicated server build | 📋 |
