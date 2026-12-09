# 2.2 – Disconnects and Reconnecting

> **Module 2 – Connection & Session** · Scene: `Scenes/2_2_Disconnect_Reconnect.unity` · Scripts: `Scripts/DisconnectLab.cs`, `Scripts/DisconnectPlayer.cs` · Prefab: `Prefabs/DisconnectPlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)

## Goal of this lesson
Players don't always leave cleanly. Sometimes they leave on their own, sometimes the server kicks them, sometimes the connection just drops (the host closed, the internet went away). In this lesson you learn three things:
1. Understand **why** a connection ended.
2. As the server, **kick** and **ban** someone.
3. As a client, **reconnect automatically** when the drop wasn't on purpose. But only then.

## Before you start
- [2.1 – Connection Approval](../../2_1_Connection_Approval/Docs/README.md): `ConnectionData`, `ApprovalCheck`, `response.Reason`.
- [2.1 student notes (Turkish)](../../2_1_Connection_Approval/Docs/StudentNotes.tr.md): "why does my id change when I rejoin?". This lesson continues that question.

## Key ideas
| Term | In one sentence |
|---|---|
| **OnConnectionEvent** | One event for every connect/disconnect. The newer replacement for `OnClientConnectedCallback` and `OnClientDisconnectCallback`. |
| **ConnectionEvent.ClientConnected / ClientDisconnected** | The event type. `data.ClientId` tells who connected/disconnected. |
| **DisconnectReason** | Why did it end? The server's reason if it wrote one, otherwise NGO's own message (starts with `[Disconnect Event]`). **Read it right away inside the callback**; it may be cleared afterwards. |
| **DisconnectClient(id, reason)** | The server kicks someone. The reason is sent to the client. |
| **Transport DisconnectEvent** | What happened at the transport (UnityTransport) level? See the table below. |
| **Persistent key** | The client id changes on every join. To recognise a player you need something that doesn't change. Here: a 4-letter key sent via `ConnectionData`. |

### Kinds of disconnect (`NetworkTransport.DisconnectEvents`)
| Event | What happened? | When is it noticed? |
|---|---|---|
| `TransportShutdown` | **I** shut down (Shutdown). | Immediately |
| `ClosedByRemote` | **The other side** closed cleanly (host closed, server kicked). | Immediately |
| `ProtocolTimeout` | **Nothing heard** from the other side for a long time (crash, internet lost). | When **Disconnect Timeout** runs out (30 s in this scene) |
| `MaxConnectionAttempts` | I tried to connect and **couldn't reach** it. | After **Max Connect Attempts × Connect Timeout** (5 × 1 s in this scene) |

All of these settings are on the **UnityTransport** component of the NetworkManager object.

### The client's decision: should I retry?
```
My connection ended
 ├─ Did I leave myself?          → DON'T retry  (I left on purpose)
 ├─ Did the server give a reason? → DON'T retry  (kicked / banned / rejected)
 └─ No reason, it just dropped   → WAIT → RETRY (at most 5 times)
```
Why not always retry? If a kicked player comes straight back, kicking is useless. A banned player retrying forever just keeps the server busy.

## How to run
1. Open the scene, press Play. Editor: **Host**. Virtual player: **Client**.
2. Top right is the "2.2" panel. Both windows show their **key** (e.g. `AB12`). Each window has a different key and it doesn't change during Play.
3. The host panel lists the connected clients with **At** (kick) / **Yasakla** (ban) buttons.

### Experiment 1: Leave yourself
Press **Shutdown** on the client.
- Host panel: `AYRILDI: client 1 ... | olay: ClosedByRemote` (left)
- Client panel: `Kendim çıktım → tekrar DENEMİYORUM.` (I left myself → not retrying)

### Experiment 2: Get kicked
Connect the client again. In the host panel press **At** next to the client.
- Client panel: `sebep: Host seni attı.` (the host kicked you) and `Sunucu sebep söyledi → tekrar DENEMİYORUM.` (the server gave a reason → not retrying)
- The client's cube disappears on the host.

### Experiment 3: Welcome back
After being kicked, press **Client** manually.
- Host panel: `client 3 = anahtar AB12 (3. giriş, TEKRAR HOŞ GELDİN)` (3rd join, welcome back; your numbers may differ)
- The cube's **color and id label changed**, because NGO thinks you're someone new. But the **key is the same** and the server recognised you.

Lesson: recognise players **by a persistent key, not by id**. In a real game that's the Player ID from the sign-in service.

### Experiment 4: A real drop and automatic reconnect
While the client is connected, press **Shutdown on the host**. Watch the client panel:
1. `Bağlantım koptu | olay: ClosedByRemote | sebep: [Disconnect Event]...` (the server gave no reason)
2. `Yeniden deneme 1/5: 2.0 sn sonra` countdown (retry 1/5 in 2.0 s)
3. `Deneme 1/5: StartClient() → True`, then within ~5 s it can't reach the host: `olay: MaxConnectionAttempts`
4. `Deneme 2/5...`

While it's retrying, press **Host** on the host again. On the next attempt the client gets in by itself: `Bağlandım. Yeni id'm: ...` (connected, my new id). The host remembers the key too: `TEKRAR HOŞ GELDİN`.

If you never restart the host, after 5 attempts: `5 deneme bitti → VAZGEÇTİM.` (gave up).

### Experiment 5: Ban
Press **Yasakla** (ban) in the host panel. Press **Client** on the client.
- Client: `sebep: Yasaklısın.` (you are banned) → no retry. (That's the 2.1 approval rejection.)
- Host panel: `Yasaklılar: AB12` (banned). Press **Temizle** (clear) and they can join again.

Difference: **Kick** = "leave for now", they can come right back. **Ban** = the doorkeeper (approval) never lets this key in again.

## Break it
**In the client window**, press **[R]**: `beklemeden yeniden bağlan: AÇIK` (reconnect without waiting: ON). Then press **Shutdown on the host**.

- Client panel: `KIR: beklemeden StartClient() → False  (IsListening=True)`
- NGO warning in the client Console: `Can't start while listening`
- Even if you restart the host, the client **never comes back**.

Why? When `ClientDisconnected` arrives, NGO **hasn't closed** the old connection yet. It calls our callback first and shuts down **afterwards**. At that moment `IsListening` is still `true`, so it refuses a new start. The right way is what the `Reconnect` coroutine does: wait until `IsListening` and `ShutdownInProgress` are false.

When you're done, turn **[R]** off and press **Client** manually.

## Code tour
**`DisconnectLab.cs`** (on the NetworkManager object, a plain MonoBehaviour)
- `Awake`: makes the 4-letter key. `Start`: puts the key into `ConnectionData`, subscribes `ApprovalCheck` and `OnConnectionEvent`.
- `ApprovalCheck` (server): rejects banned keys. Counts joins per key and records id → key.
- `OnConnectionEvent` (everyone): `ClientConnected` / `ClientDisconnected`. On a disconnect it reads `DisconnectReason` and the transport event **right away**. On a client it calls `DecideReconnect`.
- `DecideReconnect` (client): the decision tree above. Left myself / server gave a reason → stop. Otherwise `Reconnect`.
- `Reconnect` (client, coroutine): waits for NGO to shut down, waits `retryDelay`, `StartClient()`. If it fails, another `ClientDisconnected` arrives and the loop continues.
- `ServerGaveReason`: if the reason doesn't start with `[Disconnect Event]`, the server wrote it.
- `Kick` / `Ban` (server): `DisconnectClient(id, reason)`. Ban also adds the key to the `banned` set.

**`DisconnectPlayer.cs`**: color + WASD + an `id N` label above its head.

**Scene:** a copy of 2.1. NetworkManager: **Connection Approval on**, Player Prefab = DisconnectPlayer, UnityTransport **Max Connect Attempts = 5** (default 60, so one attempt would take 60 s).

## Pitfalls
- Reading `DisconnectReason` after the callback: it may be empty or something else. Copy it into a variable inside the callback.
- Calling `StartClient()` right inside the disconnect callback (Break it).
- Blindly retrying on every disconnect: kicked/banned players keep coming back.
- Retrying forever: set a limit (`maxRetries`) and wait between attempts.
- Recognising players by client id: it changes on reconnect. Use a persistent key.
- A player who crashed or lost the internet isn't noticed right away: the server waits **Disconnect Timeout** (30 s by default). Meanwhile the player stands "frozen" in the scene.
- `joinCount` and `banned` on the server live only in memory. They survive a host restart during Play but are gone when you stop Play. A real game keeps them in a database.

## Previous / Next
[← 2.1 – Connection Approval](../../2_1_Connection_Approval/Docs/README.md) · Next: 2.3 – Networked scene management · [All lessons](../../../README.md)
