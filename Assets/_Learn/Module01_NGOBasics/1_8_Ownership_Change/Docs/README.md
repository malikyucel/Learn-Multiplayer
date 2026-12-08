# 1.8 – Changing Ownership (Picking Up and Dropping Items)

> **Module 1 – NGO Basics** · Scene: `Scenes/1_8_Ownership_Change.unity` · Scripts: `Scripts/PickupPlayer.cs`, `Scripts/Crate.cs` · Prefabs: `Prefabs/PickupPlayer.prefab`, `Prefabs/Crate.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
So far an object's owner was set at spawn and never changed. In games, items change hands: you pick up a crate, drop it, someone else takes it. In this lesson the server **changes ownership during play**, and the new owner starts controlling the object.

## Before you start
- [1.4 – Ownership Flags](../../1_4_Ownership_PlayerMovement/Docs/README.md): `IsOwner`, NetworkTransform (Owner).
- [1.5 – NetworkVariable](../../1_5_NetworkVariable/Docs/README.md) and [1.6 – RPC](../../1_6_RPC/Docs/README.md).

## Key ideas
| Term | In one sentence |
|---|---|
| **ChangeOwnership(clientId)** | Changes the object's owner. **Only the server** may call it. |
| **RemoveOwnership()** | Gives ownership back to the server. Server only, too. |
| **OnGainedOwnership()** | Runs only on the **new owner's** machine: "this is mine now". |
| **OnLostOwnership()** | Runs only on the **previous owner's** machine: "this isn't mine anymore". |
| **OnOwnershipChanged(previous, current)** | Runs on **everyone**: the owner changed. |
| **NetworkObjectReference** | How to send a network object in an RPC. Not the object itself, just "which object". The server finds its own copy with `TryGet`. |
| **In-scene placed** | A NetworkObject placed in the scene ahead of time. It spawns by itself when the server starts, owned by the server. The crates in this lesson are like that. |

### Flow: the client picks up a crate
```
Client 1: [E] → find nearest crate → RequestPickupRpc(crate)
          ↓ RPC (NetworkObjectReference)
Server:   TryGet → crate found
          checks: is the crate free? is the player close?
          crate.ChangeOwnership(1)     → owner is now 1
          held.Value = true            → tell everyone "crate is held"
          ↓ network
Client 1: OnGainedOwnership → now IsOwner = true
          Update: carry the crate above the player
          NetworkTransform (Owner) → spreads the position to everyone
```
Key point: the crate's NetworkTransform is in **Owner** mode. When ownership changes, **the right to write its position** moves to the new owner too. That's why the client can carry it.

## How to run
1. Open the scene, press Play.
2. Editor: **Host**. Virtual player: **Client**.
3. There are three brown crates in the middle. All are owned by the server (0).

### Experiment 1: Pick up and carry
**In the client window**, walk to a crate with WASD and press **[E]**. The crate turns orange (the client's color), jumps above the player and moves with it. You see the same **in the host window**. The label says "Sahibi: 1" (owner: 1).

Check the Consoles:
- **Client:** `sahipliği KAZANDIM` ("I gained ownership", OnGainedOwnership) and `sahip 0 → 1` (OnOwnershipChanged).
- **Host:** `sahip 0 → 1` and `[1.8 Sunucu] client 1 aldı` (client 1 picked it up).

### Experiment 2: Drop
Press **[Q]** on the client. The crate drops to the ground, turns brown again, and its owner goes back to 0. The client Console shows `sahipliği KAYBETTİM` ("I lost ownership").

### Experiment 3: Try to take a held crate
While the client holds a crate, walk the host to it and press **[E]** on the host. The crate doesn't change. The host's Console shows `zaten 1'in elinde` ("already held by 1"). The server checked `held` and rejected the request.

### Experiment 4: What if the owner leaves?
While the client holds a crate, press **Shutdown** on the client. On the host, the crate stays where it was, turns brown, and its owner goes back to 0. The crate's NetworkObject has **Dont Destroy With Owner** on. If it were off, the crate would be **destroyed** together with its owner.

## Break it
**In the client window**, walk to a crate and press **[F]**. The client calls `ChangeOwnership` directly.

- The client's Console shows NGO's error: `Only the server can change ownership! (ignoring)`
- The crate stays brown; the label still says "Sahibi: 0". Nothing changed.

Lesson: like spawning (1.7), changing ownership is **the server's job**. The client only asks with an RPC ([E]).

## Code tour
**`PickupPlayer.cs`** (the player)
- `Update`: WASD movement. [E] finds the nearest crate and calls `RequestPickupRpc(crate.NetworkObject)`; the `NetworkObject` is converted to a `NetworkObjectReference` automatically. [Q] calls `RequestDropRpc` for the held crate. [F] is the break step.
- `RequestPickupRpc` / `RequestDropRpc` (`SendTo.Server`): sender check (1.6), finds the crate with `crateRef.TryGet(...)`, hands the work to the crate.

**`Crate.cs`** (the crate)
- `held`: NetworkVariable\<bool\>, written only by the server. Whether the crate is held.
- `ServerTryPickup`: checks it's free and close, then `ChangeOwnership` + `held = true`.
- `ServerTryDrop`: checks the caller is the holder, then `held = false` + `RemoveOwnership` + puts it on the ground.
- `OnGainedOwnership` / `OnLostOwnership` / `OnOwnershipChanged`: log and update the color. When the owner leaves, it resets `held`.
- `Update`: if **I own it and it's held**, stay above my player.

**Prefabs:** `Crate` = Cube + `NetworkObject` (**Dont Destroy With Owner** on) + `NetworkTransform` (**Owner**) + `Crate`. Three are placed in the scene. `PickupPlayer` = Cube + `NetworkObject` + `NetworkTransform` (Owner) + `PickupPlayer`.

## Pitfalls
- Calling `ChangeOwnership` on a client: error, nothing changes.
- If the crate's NetworkTransform were in **Server** mode, the client couldn't carry it even after gaining ownership (the every-frame overwrite from 1.4).
- Not checking "is the crate free?" on the server: two players could steal the same crate from each other.
- With **Dont Destroy With Owner** off, the object is destroyed when its owner leaves. For items it should usually be on.
- Changing ownership very often: each change is a network message, and during latency both sides may briefly think they are in charge.
- Trying to send a `GameObject` or `Crate` in an RPC. Use `NetworkObjectReference` to send network objects.

## Previous / Next
[← 1.7 – Spawn & Despawn](../../1_7_Spawn_Despawn/Docs/README.md) · Next: [2.1 – Connection Approval →](../../../Module02_ConnectionSession/2_1_Connection_Approval/Docs/README.md) · [All lessons](../../../README.md)
