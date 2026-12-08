# 1.4 – Ownership Flags & Player Movement

> **Module 1 – NGO Basics** · Scene: `Scenes/1_4_Ownership_PlayerMovement.unity` · Scripts: `Scripts/OwnerMovement.cs`, `Scripts/OwnershipBadge.cs` · Prefab: `Prefabs/OwnershipPlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
Every machine has a copy of every player (1.3). So when you press a key, **which cube** should move? In this lesson you use `IsOwner` to control only your own player, and let **NetworkTransform** carry the movement to the other machines.

## Before you start
- [1.3 – NetworkObject & Lifecycle](../../1_3_NetworkObject_Lifecycle/Docs/README.md): spawn, `OnNetworkSpawn`, "every machine has a copy of every player".

## Key ideas
| Term | In one sentence |
|---|---|
| **Owner** | The client that owns a NetworkObject. A player prefab is owned by the client it was spawned for. Other objects are owned by the server by default. |
| **OwnerClientId** | The owner's client id. **Same on every machine**: if the owner is 1, everyone sees "owner 1". |
| **IsOwner** | "Am **I** the owner of this copy?" Differs per machine: true on exactly one machine for a given player. |
| **IsLocalPlayer** | `IsOwner` + "this is my player object". Same as IsOwner on the player prefab. False for a gun or bullet you own. |
| **IsServer / IsClient / IsHost** | This **machine's** role. Not tied to the object: on the host, all three are true on every object. |
| **NetworkTransform** | Copies position, rotation and scale from the authority to everyone else. |
| **Authority Mode** | Who may write the NetworkTransform: **Server** (server only) or **Owner** (owner only). |

### Table: host + 1 client, 2 cubes on screen
| Machine | Cube | OwnerClientId | IsOwner | IsLocalPlayer |
|---|---|---|---|---|
| Host (id 0) | blue | 0 | **True** | **True** |
| Host (id 0) | orange | 1 | False | False |
| Client (id 1) | blue | 0 | False | False |
| Client (id 1) | orange | 1 | **True** | **True** |

The `OwnerClientId` column matches on both machines. `IsOwner` is true on a different cube on each machine.

### Movement flow (Authority Mode = Owner)
```
Owner machine: read input → change transform.position
        ↓ NetworkTransform (per tick, only when something changed)
Other machines: smoothly move (interpolate) to the received position
```
Our script sends **nothing** over the network. NetworkTransform does all the syncing.

## How to run
1. Open the scene, press Play.
2. Editor: **Host**. Virtual player (Multiplayer Play Mode): **Client**.
3. In whichever window has focus, move your cube with **WASD / arrow keys**. Watch it move in the other window too.
4. Compare the labels above the cubes in both windows. The `[1.4]` console logs print the same flags.

## Code tour
**`OwnerMovement.cs`**
- `OnNetworkSpawn()`: **only the owner** sets the start position (offset by id). Everyone else gets it from NetworkTransform.
- `Update()`: first `IsSpawned`, then `if (!IsOwner) return;`. That one line is the heart of the lesson.
- Uses `Keyboard.current` from the Input System (nothing network-specific).
- The `[I]` and `[N]` keys toggle the break mode (below). Only the owned cube listens to them and draws the top-right panel.

**`OwnershipBadge.cs`**
- The color is not synced: every machine **computes the same color** from `OwnerClientId`. Deterministic code with the same input needs no sync.
- `OnGUI()` draws the flags above the cube (via `WorldToScreenPoint`).

**Prefab:** `NetworkObject` + `NetworkTransform` (**Authority Mode = Owner**) + the two scripts.

## Break it
The break steps are toggled **with keys during Play**. No prefab changes needed. The panel in the top-right shows the state. Settings apply **only to that window**.

With host and client connected, try it **in the host window**:

1. **[I]: turn off the IsOwner check.** Press WASD. **Still only your own cube moves.** Why? The script moves the orange cube too, but you are not its owner. On that cube NetworkTransform overwrites the position with the owner's (client's) value **every frame**, before rendering. So your value is never visible, not even for one frame.
   → Lesson: with Authority = Owner, NetworkTransform protected you.
2. **[N]: also turn off NetworkTransform on the other cube** (keep I on). Press WASD. Now **both cubes** move in the host window. Look at the client window: the orange cube **stays where it was**. The two screens now show different things. That's "everyone in their own world" without sync.
3. **Press [N] again:** NetworkTransform turns back on and the orange cube returns to its real position from its owner (at the latest when the client moves it again).
4. **Press [I] again:** back to normal.

**Why didn't the prefab checkbox work?** Changing it in the Inspector during Play only affects the editor window; the virtual player is a separate Unity copy. If you change the prefab before Play, the virtual player must also reload it. If it doesn't, the two sides run different settings and the server rejects the client ("disconnected by server"). That's why the break steps are bound to keys.

**Advanced (optional): Authority Mode = Server.** Stop Play, set `NetworkTransform → Authority Mode = Server` on the prefab, turn the virtual player off and on in Multiplayer Play Mode, start again. The host can move its own cube. The client **can't move its own cube at all**, because authority is now on the server. Fixing that needs the client to send its input to the server with an RPC (later lesson). Afterwards set it back to `Owner` and restart the virtual player again.

## Pitfalls
- Reading `IsOwner` in `Awake` / `Start` (see 1.3). In `Update`, check `IsSpawned` first.
- Using `IsServer` / `IsHost` to mean "is this my cube": they are the **machine's** role, not the object's. On the host they are true on every cube.
- Owner authority means **trusting the client**: a cheating client can teleport anywhere. Fine for learning and co-op. Competitive games need server-authoritative movement.
- Writing the same object's position from both a script and NetworkTransform on different sides. Rule: **only the authority** writes the position.
- Forgetting to add the prefab to `DefaultNetworkPrefabs` (NGO usually adds it automatically; check to be sure).

## Previous / Next
[← 1.3 – NetworkObject & Lifecycle](../../1_3_NetworkObject_Lifecycle/Docs/README.md) · Next: [1.5 – NetworkVariable →](../../1_5_NetworkVariable/Docs/README.md)
