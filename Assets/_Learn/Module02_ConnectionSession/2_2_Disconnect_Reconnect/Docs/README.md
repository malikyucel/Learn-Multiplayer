# 2.2 – Disconnects and Reconnecting

> **Module 2 – Connection & Session** · Scene: `Scenes/2_2_Disconnect_Reconnect.unity` · Scripts: `Scripts/DisconnectLab.cs`, `Scripts/DisconnectPlayer.cs` · Prefab: `Prefabs/DisconnectPlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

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
| **DisconnectReason** | Why did it end? The server's reason if one was sent (`DisconnectClient(id, reason)`, or NGO's own `Disconnected due to host shutting down.` when the host closes), otherwise NGO's technical message (`[Disconnect Event]...`). **Read it right away inside the callback**; it may be cleared afterwards. |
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
 ├─ Did I leave myself?                 → DON'T retry  (I left on purpose)
 ├─ Did the server send me away ON PURPOSE? → DON'T retry  (reason "Host seni attı." / "Yasaklandın." / "Yasaklısın.")
 └─ No (host closed, couldn't reach it)  → WAIT → RETRY (at most 5 times)
```
We answer "on purpose?" by looking at the reason. Server and client run the same script, so both know these three reason texts (`KickReason`, `BanReason`, `BannedReason`). Real games send a reason **code** instead of text.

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
- Client panel: `sebep: Host seni attı.` (the host kicked you) and `Bilerek gönderildim ('Host seni attı.') → tekrar DENEMİYORUM.` (sent away on purpose → not retrying)
- The client's cube disappears on the host.

### Experiment 3: Welcome back
After being kicked, press **Client** manually.
- Host panel: `client 3 = anahtar AB12 (3. giriş, TEKRAR HOŞ GELDİN)` (3rd join, welcome back; your numbers may differ)
- The cube's **color and id label changed**, because NGO thinks you're someone new. But the **key is the same** and the server recognised you.

Lesson: recognise players **by a persistent key, not by id**. In a real game that's the Player ID from the sign-in service.

### Experiment 4: A real drop and automatic reconnect
While the client is connected, press **Shutdown on the host**. Watch the client panel:
1. `Bağlantım koptu | olay: ClosedByRemote | sebep: Disconnected due to host shutting down.` (NGO sends this to clients when the host closes. Not a kick on purpose, so we retry.)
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
**What are we trying?** The correct code (`Reconnect`) first **waits for NGO to close** the old connection, then reconnects. In this break step we remove that wait: the moment the disconnect news arrives, we call `StartClient()`. Like hanging up and redialing before the line is free: you get a busy tone.

**Steps** (both windows in Play, client connected):
1. Click the **client window**, press **[R]**. The panel should say `beklemeden yeniden bağlan: AÇIK` (reconnect without waiting: ON).
2. In the **host window**, press **Shutdown** on the ConnectionPanel.
3. Watch the client panel:
   - `Bağlantım koptu | ... | sebep: Disconnected due to host shutting down.`
   - `KIR: beklemeden StartClient() → False  (IsListening=True)`
   - `StartClient() reddedildi! Console'daki uyarıya bak.` (StartClient was refused)
4. NGO's warning in the client Console: `Can't start while listening`.
5. Press **Host** on the host again. The client **does not come back**: it spent its only try on the busy tone and never tried again. With [R] off (Experiment 4) it did come back.

**Why was it refused?** When `ClientDisconnected` arrives, NGO **hasn't closed** the old connection yet. It calls our callback first and shuts down **afterwards**. At that moment `IsListening` is still `true`, so NGO says "I already have a connection open" and refuses. The right way is what `Reconnect` does: wait until `IsListening` and `ShutdownInProgress` are false.

When you're done, press **[R]** again (off) and press **Client** manually.

> **Note:** `Role: Client` on the ConnectionPanel **does not mean you're connected**. If there's a counter like `Connecting... 3.0s` under it, you're still knocking on the door. You know you're in when the 2.2 panel says `Bağlandım. Yeni id'm: ...` (connected, my new id).

## Code tour
**`DisconnectLab.cs`** (on the NetworkManager object, a plain MonoBehaviour)
- `Awake`: makes the 4-letter key. `Start`: puts the key into `ConnectionData`, subscribes `ApprovalCheck` and `OnConnectionEvent`.
- `ApprovalCheck` (server): rejects banned keys. Counts joins per key and records id → key.
- `OnConnectionEvent` (everyone): `ClientConnected` / `ClientDisconnected`. On a disconnect it reads `DisconnectReason` and the transport event **right away**. On a client it calls `DecideReconnect`.
- `DecideReconnect` (client): the decision tree above. Left myself / server gave a reason → stop. Otherwise `Reconnect`.
- `Reconnect` (client, coroutine): waits for NGO to shut down, waits `retryDelay`, `StartClient()`. If it fails, another `ClientDisconnected` arrives and the loop continues.
- `KickedOnPurpose`: is the reason one of the three texts the server sends on purpose? (`KickReason`, `BanReason`, `BannedReason`)
- `Kick` / `Ban` (server): `DisconnectClient(id, reason)`. Ban also adds the key to the `banned` set.

**`DisconnectPlayer.cs`**: color + WASD + an `id N` label above its head.

**Scene:** a copy of 2.1. NetworkManager: **Connection Approval on**, Player Prefab = DisconnectPlayer, UnityTransport **Max Connect Attempts = 5** (default 60, so one attempt would take 60 s).

## Pitfalls
- Reading `DisconnectReason` after the callback: it may be empty or something else. Copy it into a variable inside the callback.
- Calling `StartClient()` right inside the disconnect callback (Break it).
- Blindly retrying on every disconnect: kicked/banned players keep coming back.
- Assuming "the server wrote a reason, so I was kicked on purpose": NGO writes a reason when the host closes too (`Disconnected due to host shutting down.`). Recognise your own reasons (or reason codes) to tell a real kick apart.
- Retrying forever: set a limit (`maxRetries`) and wait between attempts.
- Recognising players by client id: it changes on reconnect. Use a persistent key.
- A player who crashed or lost the internet isn't noticed right away: the server waits **Disconnect Timeout** (30 s by default). Meanwhile the player stands "frozen" in the scene.
- `joinCount` and `banned` on the server live only in memory. They survive a host restart during Play but are gone when you stop Play. A real game keeps them in a database.

## Previous / Next
[← 2.1 – Connection Approval](../../2_1_Connection_Approval/Docs/README.md) · Next: [2.3 – Networked scene management →](../../2_3_Network_Scenes/Docs/README.md) · [All lessons](../../../README.md)
