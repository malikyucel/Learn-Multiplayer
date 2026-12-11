# 2.5 – NetworkList: a Scoreboard

> **Module 2 – Connection & Session** · Scene: `Scenes/2_5_NetworkList_Scoreboard.unity` · Scripts: `Scripts/ScoreEntry.cs`, `Scripts/Scoreboard.cs`, `Scripts/ScorePlayer.cs` · Prefab: `Prefabs/ScorePlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
A `NetworkVariable` holds **one value**. A scoreboard is a **list**: one row per player. Players join (row added), score (row changed), leave (row removed). In this lesson you learn:
1. How to keep a list everyone sees with **`NetworkList<T>`**,
2. How to catch every change with **`OnListChanged`**,
3. That a late joiner receives the list **without events**, and what that breaks.

## Before you start
- [1.5 – NetworkVariable](../../../Module01_NGOBasics/1_5_NetworkVariable/Docs/README.md): only the server writes, `OnValueChanged` only fires for later changes.
- [2.4 – Player names](../../2_4_Player_Names/Docs/README.md): `FixedString32Bytes`, `INetworkSerializable`, `IEquatable`.

## Key ideas
| Term | In one sentence |
|---|---|
| **NetworkList&lt;T&gt;** | A list synced over the network. Default: everyone reads, **only the server writes**. |
| **Rules for T** | `unmanaged` (no `string`, class or array inside → use `FixedString` for the name) and `IEquatable<T>`. |
| **Sends changes** | When a score changes, only "row 1 is now this" is sent, not the whole list. |
| **OnListChanged** | Called on everyone whenever the list changes. `Type` says what happened (Add, Insert, Remove, RemoveAt, Value, Clear), `Index` which row, `Value` the new value, `PreviousValue` the old one (Value only). |
| **List received at spawn** | A late joiner gets the **whole** list with the spawn. **OnListChanged is not called** for it. (Same rule as `OnValueChanged` in 1.5.) |
| **Changing a row** | A row is a struct: `var e = Scores[i]; e.Score++; Scores[i] = e;` Nothing is sent until you write it back. |
| **In-scene NetworkObject** | The scoreboard belongs to no player. It lives on a NetworkObject placed in the scene, owned by the server, and spawns by itself when the host starts. |

### Our row type: ScoreEntry
```csharp
public struct ScoreEntry : INetworkSerializable, IEquatable<ScoreEntry>
{
    public ulong ClientId;            // whose row?
    public FixedString32Bytes Name;   // not string (must be unmanaged)
    public int Score;
    ...
}
```

### Where and how the list is created
```csharp
public class Scoreboard : NetworkBehaviour
{
    // Create it in the field declaration. Don't "new" it in OnNetworkSpawn.
    public NetworkList<ScoreEntry> Scores = new NetworkList<ScoreEntry>();
}
```

### Flow
```
Player connects      → server: Scores.Add(row)        → OnListChanged(Add) on everyone
Player takes coin    → server: Scores[i] = new row    → OnListChanged(Value) on everyone
Player leaves        → server: Scores.RemoveAt(i)     → OnListChanged(RemoveAt) on everyone
New player joins     → whole list arrives with spawn  → NO OnListChanged
```

## How to run
1. Open `Scenes/2_5_NetworkList_Scoreboard.unity`. Press Play. **Host** in the editor, **Client** in the virtual player.
2. Top right is the **scoreboard**, bottom right the **OnListChanged** box (the last 8 events in that window).
3. There is a spinning yellow **coin**. Walk onto it with WASD: your score goes up by 1 and the coin moves.

### Experiment 1: Adding and removing rows
- Start the host. Host event box: `Add [0] Oyuncu 0: 0`.
- Start the client. On the host: `Add [1] Oyuncu 1: 0`. Two rows in the table.
- **Shutdown** on the client. On the host: `RemoveAt [1] Oyuncu 1: 0`. The row is gone.

### Experiment 2: Scoring (the Value event)
Take the coin in any window.
- Both event boxes show a line like `Value [0] Oyuncu 0: 0 → 1`.
- The **server** gives the point: every frame it checks where the players are and adds a point when one is near the coin. The client never says "I took it".
- We find the row by `ClientId` (`IndexOf(clientId)`), we never store an index. Indexes shift when rows are removed.

### Experiment 3: Late joiner
Let the host take a few points. Then start the client (or Shutdown + Client).
- The client's table shows the host's row and score **right away**.
- But the client's event box has no event for the host's row. Only its own: `Add [1] Oyuncu 1: 0`.
- Client Console: `[2.5] Spawn: Scores.Count = 1 ...`. The host's row came with the spawn, without an event.
- That's why the table is drawn every frame **from the `Scores` list itself**. What if we trusted only the events? See Break it.

### Experiment 4: Sort on your screen, not on the network
The table looks sorted by score. That sort is **only on screen**: a copy of `Scores` is sorted, the network list stays the same.
- Let the client take the coin a few times so it's ahead of the host. On the host press **[O]**: sort the list **on the server**.
- Panel: `[O] Sunucuda sıralandı: 2 Value olayı gitti` (2 Value events sent). Two `Value` lines in the event box: the two rows swapped.
- **[O]** again: `0 Value olayı`. The list is already sorted; writing the same value sends nothing (thanks to `IEquatable`).
- Lesson: sorting the list on the network means a message for every row that moved. 10 players = up to 10 events. Sorting on screen is free.

### Experiment 5: Reset
Press **[R]** on the host: everyone's score becomes 0.
- Panel: `[R] Sıfırlandı: N Value olayı gitti`. N = the number of rows whose score was **not** already 0. A row that is already 0 sends no event.

### Experiment 6: The client tries to write the list
Press **[Y]** on the client: the client itself calls `Scores.Add(...)` to add a "Hileci" (cheater) row with 999 points.
- Red error in the client Console: `... |Scores| Write permissions (Server) for this client instance is not allowed!`
- Panel: `Scores.Count hâlâ 2` (still 2). No row was added in any window.
- Same as a NetworkVariable: by default only the server writes. If the client wants points it asks the server through an RPC, and the server decides.

## Break it
Press **[K]** in any window: the table is no longer drawn from `Scores`, but from **a copy built only from OnListChanged events** (like code that says "I update my own list on every event"). The panel shows a red `Gösterim: KIR`. Press [K] again to go back.

1. Start the host, let it take the coin 2–3 times. Then start the client.
2. **[K] on the host**: the table is the same. The host watched the list from the start and saw every event. The bug is **invisible** on the host.
3. **[K] on the client**: the host's row is **missing**, only `Oyuncu 1`. Below: `Scores.Count = 2 · kopya = 1 satır` (copy = 1 row).
4. Let the client take the coin: the event box shows `!! Kopya: Value [1] uygulanamadı, kopyada 1 satır var` (could not apply, the copy has 1 row). The score went up in the real list, not in the copy.
5. Let the host take the coin: a `Value [0]` event arrives. Row 0 of the copy was the client's own row; now it becomes **the host's row**. The client's own name disappears from its table!

Lesson: OnListChanged only tells you about **changes**, not the starting list. If you keep your own copy, copy the current `Scores` in `OnNetworkSpawn` first, then update it with events. Simpler: draw the screen from `Scores` every time.

## Code tour
**`ScoreEntry.cs`**: one row. `ClientId`, `Name` (FixedString), `Score`. `NetworkSerialize` + `Equals`.

**`Scoreboard.cs`**: on the `Scoreboard` object in the scene (NetworkObject + this script + child `Coin`).
- `Scores`: `NetworkList<ScoreEntry>`, created in the field declaration.
- `CoinPos`: where the coin is, `NetworkVariable<Vector3>`.
- `OnNetworkSpawn`: everyone subscribes to `OnListChanged`. The server subscribes to `OnClientConnectedCallback` / `OnClientDisconnectCallback` and adds whoever is already connected. (An in-scene object survives between sessions, so the server clears old rows first.)
- `AddPlayer` / `OnClientDisconnected`: `Add` and `RemoveAt`.
- `IndexOf(clientId)`: finds a row by `ClientId`.
- `AddPoint`: copy → change → write back.
- `CheckPickups` (server only): looks at the players and decides who took the coin.
- `ResetScores` [R], `SortOnServer` [O]: server experiments. [Y]: the client write attempt.
- `OnScoresChanged`: writes to the event box and Console, updates the copy.
- `ApplyToEventCopy`: the Break-it copy. Logs events it can't apply with `!!`.
- `DrawTable`: sorts `Scores` (or the copy) **for its own screen** and draws it.

**`ScorePlayer.cs`**: a cube you walk with WASD. The player doesn't hold the score, the scoreboard does.

## Pitfalls
- Creating the `NetworkList` with `new` in `OnNetworkSpawn` or later than `Awake`: NGO must know the list before spawn. Create it **in the field declaration**.
- `NetworkList<string>` or a struct with a `string` inside: doesn't compile, T must be `unmanaged`. Use `FixedString`.
- Writing `Scores[i].Score++`: it would change a copy of the struct, nothing is written to the list (C# gives a compile error for it). Copy, change, **write back**.
- Storing a row's index: when someone leaves, indexes shift. Find the row by an id (`ClientId`).
- Building the screen only from `OnListChanged`: late joiners miss rows (Break it). The bug doesn't show on the host, watch out.
- Sorting the list on the network: every moved row is a message. Sort on screen.
- `Remove(row)` searches by **value**: you must pass the exact same row (name + score). To remove by id use `IndexOf` + `RemoveAt`.
- The client writing to the list: not allowed, it logs an error. Ask the server through an RPC.

## Previous / Next
[← 2.4 – Player Names](../../2_4_Player_Names/Docs/README.md) · Next: [3.1 – Server-authoritative movement →](../../../Module03_Gameplay/3_1_Server_Authoritative_Movement/Docs/README.md) · [All lessons](../../../README.md)
