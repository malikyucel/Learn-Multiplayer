# 1.3 – NetworkObject, NetworkBehaviour & Lifecycle

> **Module 1 – NGO Basics** · Scene: `Scenes/1_3_NetworkObject_Lifecycle.unity` · Script: `Scripts/LifecycleLogger.cs` · Prefab: `Prefabs/LifecyclePlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
Understand what makes a GameObject a **network object**, and **when** network information (owner, server/client) becomes valid in its lifecycle.

## Before you start
- [1.1 – NetworkManager & Start Modes](../../1_1_NetworkManager_StartModes/Docs/README.md): starting Host/Client, client ids, connection events.

## Key ideas
| Term | In one sentence |
|---|---|
| **NetworkObject** | The object's network ID card. Without it, an object exists only on your machine. Its `NetworkObjectId` is the same on every machine, so "object 17" means the same thing everywhere. |
| **NetworkBehaviour** | A `MonoBehaviour` that knows about the network: `IsServer`, `IsOwner`, `OwnerClientId`, and later RPCs and NetworkVariables. Needs a NetworkObject on the same or a parent GameObject. |
| **Spawn** | Registering a NetworkObject on the network. The server spawns; every client creates its own copy. |
| **OnNetworkSpawn()** | The network's `Start()`: the object now has its network identity. Network flags are **only reliable from here on**. |
| **OnNetworkDespawn()** | The object was removed from the network (usually followed by `OnDestroy`). |
| **Player prefab** | `NetworkManager → Player Prefab`: one copy is spawned automatically for every connecting client and owned by that client. |

### Lifecycle order
```
Awake  →  OnNetworkSpawn  →  Start   …   OnNetworkDespawn  →  OnDestroy
          (network flags valid)
```
For dynamically spawned objects (like the player prefab), `OnNetworkSpawn` runs **before** `Start`, in the same frame as `Awake`.

### Every machine has a copy of every player
With a host and one client, **both** machines have **two** `LifecyclePlayer` objects (owner 0 and owner 1). `IsOwner` is true on only one of them per machine.

## How to run
1. Open the scene, press Play.
2. Editor: **Host**. Virtual player (Multiplayer Play Mode): **Client**.
3. Shut down the client, then the host. Compare the `[1.3 …]` logs on both sides.

## Code tour (`LifecycleLogger.cs`)
- `Awake` / `Start` are normal Unity messages; `OnNetworkSpawn` / `OnNetworkDespawn` are **overrides** from `NetworkBehaviour`.
- `Log()` checks `IsSpawned` first: before spawn, `IsServer` / `IsOwner` are not meaningful, so it prints `not spawned`.
- `OnDestroy()` is overridden and calls `base.OnDestroy()`.

## Pitfalls
- Reading `IsOwner`, `IsServer` or `OwnerClientId` in `Awake` / `Start`: wrong or default values. Put network setup in `OnNetworkSpawn`.
- Overriding `OnDestroy` without `base.OnDestroy()`: NGO's own cleanup is skipped.
- Leaving a NetworkObject instance in the scene by accident: it becomes an *in-scene placed* object and spawns by itself (server-owned).
- A `NetworkBehaviour` without a `NetworkObject` above it does nothing on the network.

## Previous / Next
[← 1.1 – NetworkManager & Start Modes](../../1_1_NetworkManager_StartModes/Docs/README.md) · Next: [1.4 – Ownership Flags & Player Movement →](../../1_4_Ownership_PlayerMovement/Docs/README.md)
