# 3.2 – Latency and Prediction (Client Prediction)

> **Module 3 – Gameplay** · Scene: `Scenes/3_2_Latency_Prediction.unity` · Scripts: `Scripts/PlayerState.cs`, `Scripts/PredictedPlayer.cs` · Prefab: `Prefabs/PredictedPlayer.prefab`
> **3.2b** (extra part, same folder) · Scene: `Scenes/3_2b_Anticipation_Interpolation.unity` · Script: `Scripts/AnticipatedCar.cs` · Prefab: `Prefabs/AnticipatedCar.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
In 3.1 we gave the authority to the server, but it had a price: after pressing a key the client **waited** for the server's answer, so the cube started late. In this lesson we do two things together:
1. **Prediction:** the client doesn't wait. It moves its cube **right away**, "predicting" that the server will do the same.
2. **Reconciliation:** when the server's answer arrives, the client checks its prediction. If it was wrong, it **pulls** the cube to where the server says.

The authority is still on the server. The client just predicts instead of waiting. The "rubber banding" you get in games when the internet drops is exactly this correction.

## Before you start
- [3.1 – Server-Authoritative Movement](../../3_1_Server_Authoritative_Movement/Docs/README.md): input goes via RPC, the server moves.
- [2.4 – Player Names](../../../Module02_ConnectionSession/2_4_Player_Names/Docs/README.md): your own struct with `INetworkSerializable`.
- [3.1 student notes (Turkish)](../../3_1_Server_Authoritative_Movement/Docs/StudentNotes.tr.md): the "thrown back while driving" question.

## Key ideas
| Term | In one sentence |
|---|---|
| **Tick** | A fixed-interval step. Here 30 per second (the Tick Rate on the NetworkManager). The client sends one input per tick, the server moves one tick per input. |
| **Sequence number (seq)** | A number given to each input: 1, 2, 3... We use it to track which input has reached the server. |
| **Prediction** | While sending the input, the client also moves the cube itself **with the same movement code**. |
| **Pending inputs** | Inputs sent but not yet confirmed by the server. In the panel: `yolda (onaysız)` (in flight, unconfirmed). |
| **LastSeq** | The server saying "I've processed up to this number". It comes inside `PlayerState`, together with the position. |
| **Reconciliation** | Start from the server's position and **replay** the inputs still in flight. If the result equals the prediction, fine. If not, the cube is pulled there. |
| **Same code** | The prediction must use **the same** movement code as the server (`Simulate`). If it differs, every answer brings a correction. |
| **Ghost** | [G] in the panel. The small gray cube above your cube: where the server thinks you are. |

### Flow
```
Tick 41  Client: input (0,1) → seq 41 → cube moves RIGHT AWAY (prediction) → pending: [41]      → SubmitInputRpc(41, (0,1))
Tick 42  Client: input (0,1) → seq 42 → cube moves                         → pending: [41, 42]  → SubmitInputRpc(42, (0,1))
         Server: processed 41 → State = { position, LastSeq = 41 }
Tick 43  Client: State arrived: drop 41 → pending: [42]
                 start from the server's position + replay 42 = corrected position
                 same as the prediction? yes → nothing happens.  no → the cube is pulled there.
```

### Why no NetworkTransform?
NetworkTransform writes the server's position onto the cube every frame. That would wipe out the client's prediction instantly. In this lesson we carry the position ourselves with `NetworkVariable<PlayerState>`:
- **Your own cube (client):** at the predicted position.
- **Other players' cubes:** slide smoothly to the server's position.
- **The host's own cube:** at the server's position. The host is the server, it needs no prediction.

(NGO also has a ready-made component for this: `AnticipatedNetworkTransform`. We write it ourselves first to understand the idea. The ready-made component is in [3.2b](#32b--anticipatednetworktransform-and-interpolation) below.)

## How to run
1. Open `Scenes/3_2_Latency_Prediction.unity`. Press Play. **Host** in the editor, **Client** in the virtual player.
2. Do all experiments in the **client** window. The host's panel only shows a short note.
3. The brown area is **mud**: you slow down there.
4. The defaults are the correct ones: prediction on, reconciliation on, the client knows about the mud.

### Experiment 1: Prediction on and off
On the client, press **[L]** to turn on 300 ms of fake lag.
- Press **[P]** to turn prediction off and walk: like 3.1, the cube starts late and stops late.
- Press **[P]** to turn prediction back on and walk: the cube moves **right away**. But the gray ghost (the server's position) follows behind. When you stop, the ghost catches up a few frames later.
- `yolda (onaysız)` in the panel is around 10 while walking. At 30 ticks per second, about 9 inputs are in flight during 300 ms.

### Experiment 2: The internet drops (rubber banding)
You can turn [L] off. While walking on the client, press **[X]** and **keep walking**: for 2 seconds no input reaches the server.
- Your cube keeps moving (prediction). The gray ghost **stops**: no input reaches the server.
- `kaybolan` (lost) goes up in the panel and `yolda` grows. In the host window, the client's cube stands still.
- When the 2 seconds are over, your cube is **pulled back** next to the ghost. Client Console: `[3.2] Düzeltme: tahmin ... m yanlıştı, küp sunucunun dediği yere çekildi` (the prediction was ... m wrong; as far as you walked in 2 seconds).
- Lost inputs never come back. Once the server processes a higher number, the client drops them from the list and recalculates without them. That's the rubber band from the driving story.

### Experiment 3: A client that doesn't know about the mud
Keep **[L]** on, then press **[M]** to set "client knows the mud" to **hayır** (no). Walk into the mud.
- The cube **still slows down**. That's correct! The client's prediction has no mud, but reconciliation ties the cube to the server's position every tick. The server knows the mud, so the cube moves at the server's speed, which is slow. You can't outrun the server.
- To see the difference, press W **inside the mud**, then **release** it: the cube slides forward, then gets **pulled back** about 1 m. The client predicted "I went at full speed", the server said "you were in mud, you couldn't go that far".
- `Düzeltme sayısı` (correction count) in the panel goes up every tick while you walk in the mud, and `son düzeltme` (last correction) gets bigger.
- Press **[M]** to set it back to **evet** (yes) and try the same: when you release, the cube stops where it is, no pull-back. The correction count doesn't climb in the mud.
- The clearest proof that [M] really changes the prediction is in Break it: with reconciliation off, the client doesn't slow down in the mud at all.

Lesson: the prediction is only right if it runs **the same code** as the server. If the client doesn't know something the server knows (mud, a wall, a speed change), every answer brings a correction.

## Break it
Turn reconciliation off: the client trusts its prediction and ignores the server.

1. On the client press **[K]**: reconciliation `KAPALI (KIR)` (off). Press **[M]** so it doesn't know the mud.
2. Walk through the mud: your cube **gets ahead** of the ghost and never comes back. `Tahmin ↔ sunucu farkı` (prediction ↔ server difference) grows and stays.
3. Look at the host window: the client's cube is **somewhere else**. Two players in the same game see different worlds (desync).
4. Or press **[X]** to cut the internet and walk: after the outage the cube isn't pulled back, the difference stays.
5. Press **[K]** to turn reconciliation back on and walk a bit: the cube is pulled to the server's position, and both windows show the same thing again.

Lesson: prediction on its own is "trusting the client". Without reconciliation, server authority does nothing for what's on screen.

## Code tour
**`PlayerState.cs`**: the server's answer. `Position` (position on the server) + `LastSeq` (processed up to which input).

**`PredictedPlayer.cs`**
- `Simulate(pos, input, dt, knowsMud)`: the shared movement code. Both the server and the prediction call it. Mud, speed and the arena edge live here.
- `OnTick` (owner, every tick): reads the input and gives it a `seq`. The host calls `ProcessInput` directly. A client: if prediction is on, moves `predictedPos` and adds the input to `pending`, then sends it. If [X] has cut the internet it drops the input; if [L] is on it holds it.
- `ProcessInput` (server): rejects old numbers, clamps the input length to 1 (3.1), moves with `Simulate` (always knows the mud), writes `State`.
- `OnServerState` (client, when State arrives): removes everything up to `LastSeq` from `pending`. If reconciliation is on, starts from the server's position, replays `pending`, measures the difference and fixes `predictedPos`.
- `Update`: your own cube sits at `predictedPos`, other cubes slide to the server's position, the ghost sits at the server's position.

**Prefab**: `PredictedPlayer.prefab` has **no** NetworkTransform.

## Pitfalls
- Using **different** code or a different `dt` in the prediction than on the server: every answer brings a correction, and the cube gets pulled back when you stop (Experiment 3).
- Moving in `Update` with `Time.deltaTime`: every machine runs at a different FPS, so the server can't reach the same result. Use a fixed tick.
- Putting a NetworkTransform on a predicted cube: the server's position overwrites the prediction every frame.
- Skipping reconciliation: desync (Break it).
- Correcting with an instant "teleport": we did it so you can see it. Real games smooth small differences over a few frames and only teleport for big ones.
- Testing on the host: prediction never runs on the host, it has no delay. Always try on a client.
- Sending input every tick is traffic (30 RPCs per second). We don't send while standing still. Real games pack several inputs into one packet and send them "unreliable".

---

## 3.2b – AnticipatedNetworkTransform and interpolation

Above we wrote prediction by hand. NGO's ready-made `AnticipatedNetworkTransform` does the same job inside a NetworkTransform. This part shows two questions in one scene:

1. **Driver:** The car moves on the server. How do I drive smoothly without waiting? → **Anticipation**.
2. **Passenger:** My friend drives, I sit inside. Why does the car look choppy, like low FPS? → **Interpolation**.

### Key ideas
| Term | In one sentence |
|---|---|
| **`AnticipatedNetworkTransform`** | A NetworkTransform that can predict. Authority is still on the server (Authority Mode: Server). |
| **`AnticipateMove(pos)`** | Client: "The server will put me here soon", and puts the car there **right now**. |
| **`AuthoritativeState`** | The last position the server sent. The gray ghost [G] shows it. |
| **`PreviousAnticipatedState`** | Where the car was on screen just before the server update arrived. |
| **`OnReanticipate(rtt)`** | Called when a new server position arrives. NGO **first** puts the car at the server position. If you do nothing here, it stays there (a snap). `rtt` = round-trip time. |
| **`Smooth(from, to, duration)`** | Slide between two states over a duration. Interpolation uses this. |
| **Tick 10** | In this scene the NetworkManager Tick Rate is **10**, lowered to exaggerate the effect: positions arrive only 10 times per second. |

### Flow
```
Driver (client, own car):
  Every frame:   W held → AnticipateMove(pos + step) → car moves NOW. Write the step to "history".
                 When input changes → SubmitInputRpc(input) → the server moves the car (like 3.1).
  Server update (OnReanticipate):
                 NGO put the car at the server position. But that position is OLD (rtt behind).
                 new guess = server position + my steps from the last rtt (the server hasn't seen them yet)
                 AnticipateMove(new guess) → the car keeps going, no jump back.

Passenger (client, someone else's car):
  Server update (OnReanticipate):
     [I] off: do nothing → car snaps to the new position → 10 jumps per second = looks like 10 FPS
     [I] on:  Smooth(previous pos, new pos, 1 tick) → every frame fills the gap → smooth
```

The driver part is the same idea as "replay pending inputs" in 3.2. The only difference: inputs are counted by **time** ("my steps in the last rtt seconds"), not by seq number.

### How to run
1. Open `Scenes/3_2b_Anticipation_Interpolation.unity`. Press Play. **Host** in the editor, **Client** in the virtual player.
2. Each car label shows `10/sn`: how many times per second that car's position reaches you.

### Experiment 1: Passenger
1. In the **client**, press **[C]**: the passenger camera sticks to the host's car.
2. Turn interpolation **off** with **[I]**. Drive with WASD in the **host**.
3. The client view is choppy: the car jumps 10 times per second. The panel shows your screen at 60+ FPS but positions arrive 10 times per second. The camera is attached to the car, so the whole view jumps.
4. Turn **[I]** back **on**: the same 10 updates, but the car slides between them. The view is smooth.
5. Show the ghost with **[G]**: with interpolation on, the car is slightly **behind** the ghost. That's the price: showing up to 1 tick (100 ms) in the past to smooth it.

### Experiment 2: Driver (anticipation)
1. In the **client**, keep **[C]** off. Turn on the 300 ms fake lag with **[L]**.
2. Turn anticipation **off** with **[P]** and drive: the car starts late, moves in steps (only when a server position arrives), stops late. Like 3.1.
3. Turn **[P]** **on**: the car moves the moment you press. The gray ghost (server position) follows behind and catches up when you stop.
4. In the panel, `ileri bakış` (look-ahead) ≈ 300 ms + rtt: how far ahead the guess moves the server position. `son hata` (last error) stays small (a few cm).

### Break it
Turn re-anticipation off: `OnReanticipate` does nothing.

1. In the client, **[L]** on, **[P]** on. Press **[K]**: `Yeniden tahmin: KAPALI (KIR)`.
2. Stand still, then press W: the car starts right away but jumps about **2 m back** at the first server update.
3. Keep driving: the car is now just ahead of the ghost, i.e. 300 ms **behind**. Prediction exists but is wasted.
4. **Release** W: the car doesn't stop; it drives about 2 m more by itself. The server is still processing the inputs in flight.
5. Why: on every update NGO puts the car at the (old) server position. If we don't add back "the steps it hasn't seen yet", the guess is wiped each time.
6. Turn **[K]** back on: the jump at start and the slide after release are gone.

Lesson: `AnticipatedNetworkTransform` does **not keep** your prediction. Every server update wipes it. Rebuilding it in `OnReanticipate` is your job.

### Code tour
**`AnticipatedCar.cs`**
- `Update` (server): moves every car with its last input. The position is computed only on the server. The client guess is only "on screen" and corrected every update, so a fixed tick isn't required here.
- `OwnerClientUpdate` (driver client): RPC when input changes, then `AnticipateMove` and writes the step to `history`.
- `OnReanticipate`:
  - Owner: `server position + steps from the last (rtt + lag + half a tick)`. Small errors are halved (smooth), big ones snap.
  - Others: if [I] is on, `Smooth(PreviousAnticipatedState, AuthoritativeState, 1 tick)`.
- `LateUpdate`: if [C] is on, sticks the camera to someone else's car.

**Prefab**: `AnticipatedCar.prefab` = NetworkObject + `AnticipatedNetworkTransform` (Authority Mode **Server**, Interpolate **off**, rotation/scale sync off) + `AnticipatedCar`.

### Pitfalls
- Turning on NetworkTransform's own Interpolate on an `AnticipatedNetworkTransform`: it fights the prediction. That's why it's hidden in the Inspector. Smooth with `Smooth` instead.
- Leaving `OnReanticipate` empty while calling `AnticipateMove` every frame: the Break step (jump back, running behind).
- Waiting for `OnReanticipate` on the server: it's only called on clients. The server is already the authority.
- Interpolation isn't free: you always see others slightly in the past. That's why shooters let the server "look back in time" to check hits (lag compensation).
- Lowering the tick cuts traffic but pushes interpolation further back. We used 10 so you can see it. Normally 30-60.

---

## Previous / Next
[← 3.1 – Server-Authoritative Movement](../../3_1_Server_Authoritative_Movement/Docs/README.md) · Next: [3.3 – NetworkAnimator →](../../3_3_NetworkAnimator/Docs/README.md) · [All lessons](../../../README.md)
