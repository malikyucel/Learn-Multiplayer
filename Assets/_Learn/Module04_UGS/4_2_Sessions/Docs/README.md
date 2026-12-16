# 4.2 – Lobby / Sessions: Create and Join Rooms

> **Module 4 – Playing Over the Internet (Unity Gaming Services)** · Scene: `Scenes/4_2_Sessions.unity` · Script: `Scripts/SessionPanel.cs` · Player prefab: `ScorePlayer.prefab` from 2.5
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
In 4.1 we set up Relay by hand: reserve a spot, get a code, give it to the transport, `StartHost`. And you had to send the code to your friend over a chat app.

Real games usually have a **room list**: rooms are visible, you click one and join. You can also see who's in a room and whether it's full. Unity's **Lobby** service does that. The **Sessions API** ties Lobby, Relay and NGO together:

- `CreateSessionAsync(... .WithRelayNetwork())` → room record in the lobby + Relay allocation + **`StartHost` automatically**.
- `JoinSessionByIdAsync` / `JoinSessionByCodeAsync` → join the room + join Relay + **`StartClient` automatically**.
- `LeaveAsync` → leave the room + **shut down NGO**.

All the steps from 4.1 shrink to one line.

## Before you start
- [4.1 – Relay](../../4_1_Relay/Docs/README.md): sign-in, profiles, allocation, join code. Here it all happens behind the scenes.
- Same package: `com.unity.services.multiplayer`. Like Relay, Lobby must be enabled for the cloud project (if 4.1 worked it most likely is; otherwise cloud.unity.com → project → **Lobby** → enable).

## Key ideas
| Term | In one sentence |
|---|---|
| **Session (room)** | A record in the Lobby service: name, max players, the players inside, its code. |
| **Two layers** | **Lobby** = the room's notice board (who's in, is it full). Over HTTP, updated every few seconds. **NGO** = the game itself (movement, RPCs). Through Relay, instant. They are separate. |
| **`SessionOptions`** | When creating a room: `Name`, `MaxPlayers`, `IsPrivate`, `Password`, player and session properties. |
| **`.WithRelayNetwork()`** | "Run this room's game through Relay, and start NGO for me." |
| **`QuerySessionsAsync`** | Gets the list of open (non-private) rooms. |
| **Private room (`IsPrivate`)** | Not in the list, joinable **only by code**. For private games with friends. |
| **Player property** | A small piece of data attached to a player (here, the name). `Member`: only people in the room see it. `Public`: visible from outside the room too. |
| **Host** | Whoever created the room. If the host calls `LeaveAsync`, the room is deleted and everyone drops. |

### Flow
```
A (creates)                               LOBBY + RELAY (Unity)                     B (joins)
CreateSessionAsync(Name, 4, .WithRelayNetwork())
   ├─ room record in lobby ─────────────►  "Ali's room" 1/4
   ├─ Relay allocation
   └─ StartHost (automatic)
                                                     ◄───────── QuerySessionsAsync  (get the list)
                                           "Ali's room" 1/4 ──►  shows in the list
                                                     ◄───────── JoinSessionByIdAsync(id)
                                           "Ali's room" 2/4         ├─ join Relay
                                                                    └─ StartClient (automatic)
          ◄═══════════ NGO game through Relay ═══════════►
```

## How to run
1. Open `Scenes/4_2_Sessions.unity`, Play. In both windows wait for "Giriş yapıldı" (signed in).
2. **In the editor**: optionally change your name and room name, then **Oda kur** (create room). The panel shows the room name, code and the **LOBİ – oyuncular** (lobby players) list (just you, [HOST]). **NGO – rol: Host**.
3. **In the virtual player**: **Listeyi yenile** (refresh list). The room shows as `1/4`. **Katıl** (join).
4. Both windows show two names in the lobby list. In the editor the NGO line says `bağlı: 2` (connected: 2). Walk with WASD.
5. In the virtual player press **Odadan çık (LeaveAsync)** (leave room). In the editor the lobby list drops to one and the NGO connection closes (Console: `Lobi: oyuncu ayrıldı`, `NGO: bağlantı koptu`).

### Experiment 1: Lobby and NGO are separate layers
- When someone joins, the Console shows two separate lines: `Lobi: oyuncu katıldı ...` (lobby: player joined) and `NGO: bağlandı id=...` (NGO: connected). They usually arrive at different moments. One is the notice board, the other is the game.
- The names in the lobby list come from the Lobby service, not from NGO. You can see who's in the room even if the game connection never forms. That's what makes pre-game "waiting room" screens possible.

### Experiment 2: Private room
1. Leave the room. Tick **Gizli oda** (private room), **Oda kur**. The panel says `(gizli)`.
2. In the virtual player **Listeyi yenile**: the room is **not listed**.
3. In the editor **Kodu kopyala** (copy code), in the virtual player **Paste** → **Kodla katıl** (join by code). It works.

### Experiment 3: When the host leaves
- With two people in the room, press **Odadan çık** **in the editor (host)**. The room is deleted. Virtual player's Console: `Lobi: odadan çıkarıldın (ya da oda silindi)` (removed from room / room deleted) and the NGO connection drops. The panel goes back to the room list.
- The game can't go on without the host, because the NGO server was on the host's computer. (The Sessions API has a "host migration" feature, but it's not this lesson's topic.)

## Break it: leave with NetworkManager.Shutdown instead of LeaveAsync
1. Create a room in the editor, let the virtual player join.
2. **In the virtual player** press **"KIR: sadece NetworkManager.Shutdown"** (only Shutdown).
3. The virtual player's panel still looks like it's in the room, but **NGO – rol: KAPALI** (off). The SDK warns in the Console: `Do not call NetworkManager.Shutdown when using a session. Use ISession.LeaveAsync instead.`
4. **In the editor**: NGO says `bağlı: 1` (game connection closed, the cube is gone). But the **lobby list still has two people**. Nobody told Lobby "I left".
5. A third window (or you, after leaving and checking the list) sees the room as `2/4`: there's a **ghost player** inside. If the room had 4 slots and 3 people left this way, it would look "full" while only one person is playing.
6. Lesson: with Sessions, always leave with **`LeaveAsync`**. It removes you from the lobby and shuts down NGO. To fix it, press **Odadan çık (LeaveAsync)** in the virtual player.

## Code tour
**`SessionPanel.cs`** (replaces 4.1's RelayPanel, on the NetworkManager object)
- `Start`: profile + `InitializeAsync` + anonymous sign-in like 4.1, then fetch the room list.
- `CreateRoom`: `new SessionOptions { Name, MaxPlayers, IsPrivate, PlayerProperties }.WithRelayNetwork()` → `CreateSessionAsync`. There is **no** `StartHost` in the code; the SDK calls it.
- `RefreshRooms`: `QuerySessionsAsync` → list of `ISessionInfo` (name, `MaxPlayers`, `AvailableSlots`).
- `JoinById` / `JoinByCode`: `JoinSessionByIdAsync` / `JoinSessionByCodeAsync`. `StartClient` is in the SDK again.
- `Use`: subscribes to `ISession` events: `PlayerJoined`, `PlayerHasLeft`, `RemovedFromSession`, `Deleted`.
- `Leave`: `session.LeaveAsync()`. `WrongLeave`: the break step.
- `DrawRoom`: the player list comes from `session.Players`; the name is read from the `"name"` player property.

## Pitfalls
- Calling `NetworkManager.StartHost/StartClient/Shutdown` **by hand** with Sessions: the SDK already calls them. Doing it yourself splits the lobby from the game (Break it).
- The room list **doesn't refresh by itself**. `QuerySessionsAsync` is a snapshot. Here there's a "refresh" button. Querying too often hits the service's rate limit (every few seconds is enough).
- Lobby updates aren't instant; they can lag NGO by a few seconds. Put game logic (score, movement) in NGO, not in the lobby.
- If the player name isn't `Public`, it isn't visible from outside the room. Don't put sensitive data there: lobby data may be readable by everyone.
- If the host closes the game, the room is deleted. For a persistent room you need a dedicated server (4.3).
- Not giving profiles in Multiplayer Play Mode: both windows are the same player, and you get an "already in this session" kind of error.

## Previous / Next
[← 4.1 – Relay](../../4_1_Relay/Docs/README.md) · Next: [4.3 – Dedicated server build →](../../4_3_Dedicated_Server/Docs/README.md) · [All lessons](../../../README.md)
