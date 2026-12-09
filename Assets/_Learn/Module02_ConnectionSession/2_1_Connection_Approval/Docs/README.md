# 2.1 – Connection Approval (Accepting / Rejecting Players)

> **Module 2 – Connection & Session** · Scene: `Scenes/2_1_Connection_Approval.unity` · Scripts: `Scripts/ApprovalGate.cs`, `Scripts/ApprovalPlayer.cs` · Prefab: `Prefabs/ApprovalPlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
So far anyone who pressed **Client** got in, and their player spawned wherever the prefab happened to be. In a real game the server stands at the door: "Is your password right? Is there room? If I let you in, where do you spawn?" In this lesson you put a **doorkeeper** on the server.

## Before you start
- [1.1 – NetworkManager](../../../Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/README.md): connection events, `DisconnectReason`.
- [1.4 – Ownership Flags](../../../Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.md): player prefab and movement.

## Key ideas
| Term | In one sentence |
|---|---|
| **Connection Approval** (NetworkManager checkbox) | When on, NGO asks your code before letting each new client in. |
| **ConnectionApprovalCallback** | The method it asks. Runs **only on the server**. Only one can be assigned (`=`). |
| **ConnectionData** (`NetworkConfig.ConnectionData`) | The `byte[]` a client sends when connecting. Set it **before** connecting. Here: a password. |
| **request.Payload** | On the server, that same `byte[]`. |
| **request.ClientNetworkId** | The id of the client at the door. |
| **response.Approved** | `true` = come in, `false` = go away. Defaults to `false`. |
| **response.Reason** | Why you were rejected. Sent to the client, read there via `NetworkManager.DisconnectReason`. |
| **response.CreatePlayerObject** | Spawn the player prefab? Defaults to `false`! |
| **response.Position / Rotation** | Where the player spawns. If left `null`, the prefab's own value is used. |
| **response.Pending** | "Not decided yet, I'll answer later." Must be set back to `false` eventually. |

### Flow
```
Client:  ConnectionData = "1234" (password)  →  StartClient()
         ↓ connection request + ConnectionData
Server:  ApprovalCheck(request, response)
           password right?  room left?
           ✔ Approved = true, CreatePlayerObject = true, Position = spawn point
           ✘ Approved = false, Reason = "Yanlış şifre." (wrong password)
         ↓
Client:  ✔ OnClientConnected, player at the spawn point
         ✘ OnClientDisconnect, reason='Yanlış şifre.'
```
Key point: the decision happens **before any player is created**. A rejected client never sees the scene's network objects and can't send any RPC.

## How to run
1. Open the scene. Select the NetworkManager: **Connection Approval** must be ticked in the Inspector.
2. Press Play. Editor: **Host**. Virtual player: **Client**.
3. Top right is the "2.1 – Connection Approval" panel. The four colored discs on the floor are the four spawn points.

### Experiment 1: Right password, spawn points
Don't touch the password; press Host and Client. The host's cube (blue) spawns on point 0, the client's (orange) on point 1. The host panel's "Son kararlar" (last decisions) list shows `host (kendisi)` (host itself) and `client 1: KABUL` (accepted). The client Console shows `[2.1] Player (owner 1) doğdu: pozisyon ...` (spawned at position).

### Experiment 2: Wrong password
**Shutdown** the client. In the client panel change the password to `9999` and press **Client** again.
- Host panel: `client 2: RED (Yanlış şifre.)` (rejected, wrong password)
- Client Console: `OnClientDisconnect ... reason='Yanlış şifre.'`
- No new cube in the host's scene.

Note: the client id is now 2. NGO doesn't reuse ids.

### Experiment 3: Server full
Set the password back to `1234`, don't connect yet. In the host panel set **Maks. oyuncu** (max players) to `1` (host only). Now press Client: `RED (Sunucu dolu (1/1).)` (server full). Set it back to `2`, press Client: you get in.

### Experiment 4: The host approves itself too
When you start the host, the first line of the list is `host (kendisi)`. The callback runs for the host too (id 0). You can't reject the host; NGO logs a warning and approves it anyway. That's why the code approves the host right away.

## Break it
There are two break steps. Press the keys **in the host window**; the panel line switches to "AÇIK" (on). Shutdown the client before each try.

**[1] Forget CreatePlayerObject.** Turn it on, then press Client.
- Host list: `KABUL (..., CreatePlayerObject = FALSE)`.
- The client connects (ConnectionPanel shows Role: Client) but **no new cube appears anywhere**.
- Lesson: `response` starts empty. Writing `Approved = true` and forgetting `CreatePlayerObject = true` is a very common bug. It looks like "I connected but I have no player".

**[2] Never answer.** Turn [1] off, [2] on, press Client.
- Host list: `CEVAP YOK (Pending = true, hiç bitmeyecek)` (no answer, never ends).
- The client panel counts `Connecting... 1.0s, 2.0s, ...`. After ~10 s the client gives up: `OnClientDisconnect elapsed=10.x`.
- Lesson: `Pending = true` means "I'll answer later". If you never answer, the client waits for `Client Connection Buffer Timeout` (on the NetworkManager, 10 s by default) and drops.

## Code tour
**`ApprovalGate.cs`** (on the NetworkManager object in the scene, a plain MonoBehaviour)
- `Start`: `nm.ConnectionApprovalCallback = ApprovalCheck;` registered before the server starts.
- `OnGUI` (network off): the password box. What you type goes into `nm.NetworkConfig.ConnectionData` as a `byte[]`.
- `ApprovalCheck` (server): host → approve. Then in order: payload size, password, player count. If everything passes, `Approve`.
- `Approve`: `Approved`, `CreatePlayerObject`, `Position`, `Rotation`. Spawn point = number of connected players.
- `Reject`: `Approved = false`, `Reason = "..."`.
- `Update`: the [1] and [2] break keys (server only).

**`ApprovalPlayer.cs`** (player): color + WASD. It **does not set a position** in `OnNetworkSpawn`, because the server picked the spot.

**Scene:** NetworkManager (**Connection Approval on**, Player Prefab = ApprovalPlayer) + `ConnectionPanel` + `ApprovalGate`. Four points under `SpawnPoints`, each with a colored disc.

## Pitfalls
- With the **Connection Approval** box off, the callback is **never called** and everyone gets in. (NGO logs a warning.)
- The box must be the **same** on host and client. It is part of the network config fingerprint (config hash); if they differ, the client is kicked with `NetworkConfig mismatch`.
- Setting `ConnectionData` **after** `StartClient()`: too late, the data already went.
- Forgetting `CreatePlayerObject` (Break [1]).
- Setting `Pending = true` and never finishing the answer (Break [2]).
- Trusting the payload: the client sends it, it can be anything. Check its size; reject it if it can't be read.
- Sending a password in ConnectionData is **not secure**; it's only for learning. Real games log in through a service such as Unity Authentication (Module 4).
- Setting a position in the player's `OnNetworkSpawn` overwrites the spawn point the server picked.

## Previous / Next
[← 1.8 – Changing Ownership](../../../Module01_NGOBasics/1_8_Ownership_Change/Docs/README.md) · Next: [2.2 – Disconnects →](../../2_2_Disconnect_Reconnect/Docs/README.md) · [All lessons](../../../README.md)
