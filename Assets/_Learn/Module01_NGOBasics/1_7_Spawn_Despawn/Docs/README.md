# 1.7 – Spawn & Despawn (Creating Objects at Runtime)

> **Module 1 – NGO Basics** · Scene: `Scenes/1_7_Spawn_Despawn.unity` · Scripts: `Scripts/SpawnerPlayer.cs`, `Scripts/NetBall.cs` · Prefabs: `Prefabs/SpawnerPlayer.prefab`, `Prefabs/NetBall.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
So far the only network object was the player, and NGO spawned it automatically. In a real game you create and destroy things like bullets, balls and items **at runtime**. In this lesson the server **spawns** and **despawns** objects, and you see why a client can't do it itself.

## Before you start
- [1.3 – NetworkObject & Lifecycle](../../1_3_NetworkObject_Lifecycle/Docs/README.md): spawn, `OnNetworkSpawn` / `OnNetworkDespawn`.
- [1.6 – RPC](../../1_6_RPC/Docs/README.md): the client asks the server for something.

## Key ideas
| Term | In one sentence |
|---|---|
| **Instantiate** | Unity's normal copy command. The object exists **only on that machine**; it knows nothing about the network. |
| **Spawn()** | Registers an instantiated NetworkObject on the network. Now **every client creates its own copy**. Owned by the server. |
| **SpawnWithOwnership(clientId)** | Same, but owned by the client you pass. |
| **Despawn()** | Removes the object from the network. By default it also **destroys** the copy on every machine. |
| **Server only** | **Only the server** may Spawn and Despawn. A client that wants it asks with an RPC (1.6). |
| **Network Prefabs list** | Every prefab you spawn must be in `DefaultNetworkPrefabs`. When the server says "create one of this prefab", the client finds what to copy in this list. |

### Flow: the client wants a ball
```
Client: [B] → RequestBallRpc()
        ↓ RPC
Server: Instantiate(ballPrefab)        → ball exists only on the server
        ball.SpawnWithOwnership(1)     → "everyone create this ball"
        ↓ network
Everyone: create their own copy → OnNetworkSpawn
        ... 3 seconds ...
Server: ball.Despawn()
        ↓ network
Everyone: OnNetworkDespawn → copy is destroyed
```

## How to run
1. Open the scene, press Play.
2. Editor: **Host**. Virtual player: **Client**.
3. Do the experiments below. The top-right panel shows the ball count in that window.

### Experiment 1: Ask for a ball
**In the client window, press [B].** An orange ball (the client's color) flies forward on both screens and disappears on both after 3 seconds. Both Consoles log `spawn oldu` (spawned) and `despawn oldu` (despawned). The host's Console also shows `[1.7 Sunucu] client 1 için top spawn edildi` (ball spawned for client 1).

Press [B] on the host too: a blue ball. Press it quickly a few times: the "ağda" (on network) count in the panel goes up and down **the same** in both windows.

### Experiment 2: Who moves it?
The ball's `Update` moves it only **on the server**. On the client, the ball moves thanks to NetworkTransform (Authority = Server). Even though the client owns the ball, movement authority stays with the server. **Ownership and authority are separate settings** (as in 1.4).

## Break it
**In the client window, press [G].** The client `Instantiate`s the ball itself and calls `Spawn()`.

- The client's Console shows NGO's error: `Only server can spawn NetworkObjects.`
- A **dark grey** ball flies on the client's screen. The panel says "hayalet 1" (ghost 1).
- **Look at the host window:** nothing there. This ball was never registered on the network; it lives only on the client's machine.

Now **press [G] in the host window.** This time it works: the ball appears on both screens (blue, owned by the server). The host is the server, so it may spawn. Same code, different machine, different result.

Lesson: **creating things on the network is the server's job.** The client only asks.

## Code tour
**`SpawnerPlayer.cs`** (the player cube)
- `ballPrefab`: the `NetBall` prefab, assigned in the Inspector. Its type is `NetworkObject`, so `Instantiate` returns a `NetworkObject` directly.
- `RequestBallRpc` (`SendTo.Server`): sender check (1.6), `Instantiate`, `SpawnWithOwnership(sender)`.
- `SpawnGhostBall`: the break step. `Instantiate` + `Spawn()`, then checks `IsSpawned` to see if it worked.
- `OnGUI`: counts `NetBall`s in the scene: `IsSpawned` ones are "on network", the rest are "ghosts".

**`NetBall.cs`** (the ball)
- `OnNetworkSpawn`: color by owner. Runs on every machine.
- `Start`: if not spawned, paints it dark grey as a "ghost".
- `Update`: movement and lifetime run **only on the server** (and on ghosts). When time is up, the server calls `NetworkObject.Despawn()`, a ghost calls `Destroy()`.
- `OnNetworkDespawn`: logs that the despawn reached every machine.

**Prefabs:** `NetBall` = Sphere + `NetworkObject` + `NetworkTransform` (**Server**) + `NetBall`. `SpawnerPlayer` = Cube + `NetworkObject` + `NetworkTransform` (Owner) + `SpawnerPlayer`.

## Pitfalls
- Calling `Spawn()` on a client: error, and the object stays only on your machine. Ask the server with an RPC.
- Forgetting to add the prefab to the Network Prefabs list: clients can't create the object.
- Setting things that must be ready before spawn (position, initial values) **after** Spawn. Pass the position to `Instantiate`.
- Deleting a network object with `Destroy()` on a client. Removing (despawning) is the server's job.
- Spawning/despawning very often: each one is a network message. For many things like bullets, **object pooling** comes later.

## Previous / Next
[← 1.6 – RPC](../../1_6_RPC/Docs/README.md) · Next: [1.8 – Changing Ownership →](../../1_8_Ownership_Change/Docs/README.md)
