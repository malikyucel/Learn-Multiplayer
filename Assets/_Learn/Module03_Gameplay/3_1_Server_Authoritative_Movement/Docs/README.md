# 3.1 – Server-Authoritative Movement

> **Module 3 – Gameplay** · Scene: `Scenes/3_1_Server_Authoritative_Movement.unity` · Script: `Scripts/ServerMovePlayer.cs` · Prefab: `Prefabs/ServerMovePlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
In 1.4 every player moved their own cube **themselves**. The NetworkTransform's authority was **Owner**, and the client said "I'm here". The server believed it. A cheating client could claim any position it liked.

In this lesson we give the authority to the server:
- The client only sends its **input**: "I'm pressing W".
- The **server** moves the cube and sends the new position to everyone.
- The server checks the input: if an input arrives that the keys can't produce, it fixes it.

There is a price: the client's own cube now moves **with a delay**. You'll see that too.

## Before you start
- [1.4 – Ownership and Player Movement](../../../Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.md): `IsOwner`, NetworkTransform.
- [1.6 – RPC](../../../Module01_NGOBasics/1_6_RPC/Docs/README.md): `[Rpc(SendTo.Server)]`.
- [2.1 – Connection Approval](../../../Module02_ConnectionSession/2_1_Connection_Approval/Docs/README.md): don't trust what the client sends.

## Key ideas
| Term | In one sentence |
|---|---|
| **Authority** | Who decides the true value of something. Here: the cube's position. |
| **NetworkTransform: Owner** | The owner moves the cube and sends its position to everyone (1.4). Feels fast, open to cheating. |
| **NetworkTransform: Server** | The server moves the cube and sends its position to everyone. Even if a client writes `transform.position`, the server's position overwrites it on the next update. |
| **Input** | The only thing the client sends: "which way I want to go" (W/A/S/D → `Vector2`). |
| **Checking the input** | Input from the keys has a length of at most 1. If it's bigger, it's a cheat or a bug: the server clamps it to 1. |
| **RTT (round-trip time)** | The time for a message to reach the server and its answer to come back. Client presses a key → input goes to the server → server moves → new position comes back. There's at least one RTT in between. |

### Flow
```
Client (owner):  pressed W → input changed to (0, 1) → SubmitInputRpc((0, 1))
                 ↓ network (half an RTT)
Server:          check input: length ≤ 1? → serverInput = (0, 1)
                 every frame: transform.position += direction * speed * deltaTime   (can't leave the arena)
                 NetworkTransform (Server) sends the new position
                 ↓ network (half an RTT)
Everyone:        the cube moves. Including the owner: it also learns its position from the server.
```

### Send input only when it changes
The client doesn't send an RPC every frame, only when the input **changes**: once when you press a key, once when you release it. The server keeps the last input and keeps moving the cube until the key is released. Look at `RPC sayısı` (RPC count) in the panel: holding W for 3 seconds is only 2 RPCs.

## How to run
1. Open `Scenes/3_1_Server_Authoritative_Movement.unity`. Press Play. **Host** in the editor, **Client** in the virtual player.
2. The panel at the top right only shows up for your own cube.
3. Walk with WASD.

### Experiment 1: Host vs client
- **Walk on the host**: the cube moves the moment you press the key. The host is also the server, its input never goes over the network.
- **Walk on the client**: the cube starts a little late and stops a little late. You wait for the input to reach the server and the new position to come back. Look at `RTT` in the panel. It's tiny because you're on the same machine, but NetworkTransform's smoothing (interpolation) adds some delay too.
- This is the "host advantage": the host has zero delay, the clients don't.

### Experiment 2: Fake lag
Press **[L]** on the client: the input is held for 300 ms before it's sent. As if you were playing on a faraway server.
- Walk: the cube starts clearly after you press the key, and keeps walking for a while after you let go.
- That's the price of server-authoritative movement. In **3.2** we fix it with "prediction": the client moves its own cube without waiting for the server, then corrects it with the server's answer.
- (Note: this lesson only delays the way there. In reality the way back is delayed too.)

### Experiment 3: RPC count
On the client, hold W for a few seconds and release. `RPC sayısı` went up by 2. Now press and release W and D one after another: it goes up by 1 on every change. Sending every frame would be 60 RPCs per second at 60 FPS.

## Break it
A speed hack: imagine a cheating client that sends an input of **5** instead of 1.

1. Press **[H]** on the client: speed hack on (red `AÇIK` in the panel). Walk.
   - The cube walks at **normal speed**.
   - Host Console: `[3.1] Sunucu: oyuncu 1 5.0 boyunda girdi yolladı → 1'e indirildi` (player 1 sent an input of length 5.0 → clamped to 1).
   - The server checked the input's length. It knows the keys can't produce an input that big, so it fixed it.
2. Press **[V]** on the host: turn the server's input check off (red `KAPALI (KIR)` in the panel).
3. Walk on the client: the cube moves **5 times faster**, in both windows. The server believed the client, and the cheat **really** worked.
   - It still stops at the arena edge: the edge rule is still on the server and we didn't turn it off.
4. Press **[V]** on the host again: the check is back on, and the cheating client walks at normal speed again.

Lesson: even with authority on the server, if the server **doesn't check** the client's input, the cheat still works. Server authority gives you "a place where you can check"; you still have to write the check.

## Code tour
**`ServerMovePlayer.cs`**
- `OnNetworkSpawn`: the **server** picks the starting position.
- `OwnerUpdate` (owner only): reads WASD and builds the input. If [H] is on, multiplies it by 5. If the input changed, calls `Send` (or, if [L] is on, puts it in the `delayed` list and sends it 300 ms later).
- `SubmitInputRpc` (runs on the server): if `serverValidates` is on, clamps an input longer than 1 with `ClampMagnitude` and logs it. Then stores it in `serverInput`.
- `ServerUpdate` (server only): moves in the `serverInput` direction every frame and stops at the arena edge.
- `DrawPanel`: input, RPC count, RTT (`NetworkTransport.GetCurrentRtt`), [L] [H] [V] states.

**Prefab**: the NetworkTransform on `ServerMovePlayer.prefab` has **Authority Mode** set to **Server**. In 1.4's prefab it was Owner. This is the most important setting of the lesson.

## Pitfalls
- Leaving NetworkTransform on **Owner** and moving on the server: the authority is the owner's, so the server's position isn't sent, and on the server the position from the owner overwrites it every frame. The client's cube doesn't move at all.
- Writing `transform.position` on the client: with server authority, the server's position overwrites it on the next update. You won't even see it.
- Sending input via RPC every frame: lots of useless traffic. Send on change. (Real games do send input every tick and resend it against packet loss. That comes together with prediction.)
- Not checking the input: its length, direction, how often it arrives. Server authority alone doesn't stop cheats (Break it).
- Testing on the host and thinking "there's no lag": the host's delay is always zero. Always try from a client too.

## Previous / Next
[← 2.5 – NetworkList: a Scoreboard](../../../Module02_ConnectionSession/2_5_NetworkList_Scoreboard/Docs/README.md) · Next: [3.2 – Latency and prediction →](../../3_2_Latency_Prediction/Docs/README.md) · [All lessons](../../../README.md)
