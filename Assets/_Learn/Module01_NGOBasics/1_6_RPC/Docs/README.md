# 1.6 – RPC (Remote Procedure Call)

> **Module 1 – NGO Basics** · Scene: `Scenes/1_6_RPC.unity` · Scripts: `Scripts/RpcPlayer.cs`, `Scripts/RpcLessonPanel.cs` · Prefab: `Prefabs/RpcPlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
In 1.5 the client couldn't write the server's variable (`colorIndex`): "no write permission". The right way is to **ask** the server. In this lesson you use **RPCs** to run a method on another machine, have the server **validate** the request, and learn the difference between an RPC and a NetworkVariable.

## Before you start
- [1.5 – NetworkVariable](../../1_5_NetworkVariable/Docs/README.md): write permissions, `OnValueChanged`, late join.

## Key ideas
| Term | In one sentence |
|---|---|
| **RPC** | A "run this method **over there**" message. You call it; the body runs on the target machine. |
| **`[Rpc(SendTo.X)]`** | Says **where** the method runs. The method name **must end with `Rpc`**, or you get a compile error. |
| **SendTo.Server** | The body runs only on the server. For client → server requests. |
| **SendTo.Everyone** | The body runs on everyone (including the caller). |
| **SendTo.SpecifiedInParams** | You pick the target when calling, e.g. one client with `RpcTarget.Single(clientId, RpcTargetUse.Temp)`. |
| **RpcParams** | The last parameter. The server reads `rpcParams.Receive.SenderClientId` to learn **who sent the request**. |
| **InvokePermission** | Who may call the RPC? Default **Everyone**: any client can call it, even on someone else's object! |

### Flow: the client wants to change its color
```
Client: [C] → RequestColorChangeRpc()          (body does NOT run here)
        ↓ network
Server: RequestColorChangeRpc body runs
        → is the sender the owner of this cube? (validation)
        → yes: colorIndex.Value++   (server may write)
        ↓ NetworkVariable
Everyone: OnValueChanged → color changes
```
The RPC carries the **request**; the NetworkVariable spreads the **result**.

### RPC or NetworkVariable?
| | NetworkVariable | RPC |
|---|---|---|
| Carries | **State** (color, health, score) | **Event / request** (jump, fire, "change my color") |
| Seen by late joiners? | **Yes**, they get the current value | **No**, the event is in the past |
| Who writes / calls | By write permission | Default: anyone |

## How to run
1. Open the scene, press Play.
2. Editor: **Host**. Virtual player: **Client**.
3. Do the experiments below. Watch both the labels above the cubes and the Console of both windows.

### Experiment 1: The client asks the server
**In the client window, press [C].** The client's cube changes color on both screens. What failed in 1.5 works now! The host's Console shows `[1.6 Sunucu] client 1 isteği → …`: the body ran **on the server**, and the server knows who sent it.

Press [C] on the host too: the host's cube changes. The host is the server, so the RPC runs locally, immediately.

### Experiment 2: Send an event to everyone
Press **[P]** in one window: that cube bounces once **on both screens**. Both Consoles log `PulseRpc geldi` ("PulseRpc arrived").

### Experiment 3: Event or state?
Shut down the client. On the host, change the color with **[C]** and bounce a few times with **[P]**. Then reconnect the client. The client sees the **right color** (NetworkVariable). But it **never sees** the bounces (RPC events are in the past). Rule: anything lasting is a NetworkVariable, anything momentary is an RPC.

## Break it
The top-right panel has **[V]**. It only matters in the **host window**, because the validation code runs on the server.

1. **In the client window, press [X]:** the client tries to change the host cube's color. The label shows a red "Sunucu isteğini REDDETTİ!" ("server REJECTED your request"). The host's Console shows a `REDDEDİLDİ` (rejected) warning: the server saw that the sender (1) is not the cube's owner (0).
2. **In the host window, press [V]** (the panel should say "KAPALI" = off). Validation is off.
3. **Press [X] in the client window again:** the host's cube **changes**! The cheat worked. NGO allowed it, because the RPC's default permission is Everyone.
4. Press **[V]** on the host to turn validation back on.

Lesson: **never trust the client.** Validate every request on the server. For simple cases you can also write `[Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]` so NGO blocks calls from non-owners automatically.

## Code tour
**`RpcPlayer.cs`**
- `RequestColorChangeRpc` (`SendTo.Server`): checks the sender with `SenderClientId`, validates, writes `colorIndex`. If it rejects, it sends `RejectedRpc` to that client only.
- `RejectedRpc` (`SendTo.SpecifiedInParams`): the target is picked at call time with `RpcTarget.Single(sender, RpcTargetUse.Temp)`.
- `PulseRpc` (`SendTo.Everyone`): only sets `pulseStart`; `Update` plays the bounce.
- `Update()`: the bounce runs on every copy; only the owner reads keys. [X] finds a cube it doesn't own and calls that cube's RPC.

**`RpcLessonPanel.cs`**: the key panel and the [V] setting.

**Prefab:** `NetworkObject` + `NetworkTransform` (Owner, **Scale sync off**) + `RpcPlayer`. With scale sync on, NetworkTransform would carry the bounce and you couldn't see the RPC's effect.

## Pitfalls
- Not ending the method name with `Rpc`: compile error.
- Thinking the RPC body runs **where you call it**. A `SendTo.Server` RPC body never runs on the client.
- Not checking the sender on the server: default permission is Everyone, so cheating stays possible.
- Sending lasting state with an RPC: late joiners miss it. Use a NetworkVariable for state.
- Calling an RPC before spawn (`IsSpawned` false): it isn't sent.
- Passing reference types (`GameObject`, `string`…) as RPC parameters. Send value types. For objects there's `NetworkObjectReference` (later).

## Previous / Next
[← 1.5 – NetworkVariable](../../1_5_NetworkVariable/Docs/README.md) · Next: [1.7 – Spawn & Despawn →](../../1_7_Spawn_Despawn/Docs/README.md)
