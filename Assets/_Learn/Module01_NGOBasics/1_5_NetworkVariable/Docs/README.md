# 1.5 – NetworkVariable

> **Module 1 – NGO Basics** · Scene: `Scenes/1_5_NetworkVariable.unity` · Scripts: `Scripts/NetVarPlayer.cs`, `Scripts/NetVarLessonPanel.cs` · Prefab: `Prefabs/NetVarPlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
In 1.4, NetworkTransform synced the position for us. But how do you sync your own data, like **score, health or color**? Answer: **NetworkVariable**. In this lesson you put a variable on the network, decide **who may write it**, and get notified when its value changes.

## Before you start
- [1.4 – Ownership Flags & Player Movement](../../1_4_Ownership_PlayerMovement/Docs/README.md): `IsOwner`, the idea of authority.

## Key ideas
| Term | In one sentence |
|---|---|
| **NetworkVariable\<T\>** | A variable whose value is sent to the other machines automatically when it changes. `T` must be a value type (`int`, `float`, `bool`, `Vector3`, `Color`, struct…). |
| **.Value** | Reads and writes the value. A write is sent on the next network tick. |
| **Write Permission** | Who may write? **Server** (default) or **Owner**. If someone without permission writes, NGO logs an error and the value **does not change**. |
| **Read Permission** | Who may read? **Everyone** (default) or **Owner**. |
| **OnValueChanged** | Event called when the value changes: `(previousValue, newValue)`. |
| **Late join** | A client that joins later automatically gets the **current value** of every NetworkVariable. A normal variable can't do that. |

### Three variables in this lesson
| Variable | Type | Who writes | Key |
|---|---|---|---|
| `score` | NetworkVariable\<int\> | **Owner** | Space |
| `localScore` | plain `int` | everyone, on their own machine | Space (together with score) |
| `colorIndex` | NetworkVariable\<int\> | **Server** (default) | C |

```csharp
// Owner writes, everyone reads
NetworkVariable<int> score = new NetworkVariable<int>(
    0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

// No permissions given: only the server writes
NetworkVariable<int> colorIndex = new NetworkVariable<int>(0);
```

### Golden rule: OnValueChanged + apply the initial value on spawn
`OnValueChanged` runs only when the value **changes**. A late-joining client receives the current value, but **OnValueChanged is not called** for that first value. So:
```csharp
public override void OnNetworkSpawn()
{
    colorIndex.OnValueChanged += OnColorChanged; // future changes
    ApplyColor(colorIndex.Value);                // the current value
}
```

## How to run
1. Open the scene, press Play.
2. Editor: **Host**. Virtual player: **Client**.
3. Do the experiments below. Compare the labels above the cubes in both windows.

### Experiment 1: NetworkVariable vs plain int
In the host window, press **Space** a few times. On the host's own cube (label says "BEN" = "me"), `score` and `localScore` go up together. **Look at the client window:** on that cube `score` went up, `localScore` is still **0**. A plain variable never travels over the network.

Press Space in the client window too: `score` on the client's cube rises on both screens, because write permission is **Owner**.

### Experiment 2: Server-authoritative variable
In the host window, press **C**: the host cube's color changes on both screens. The host is the server, so it may write.

In the client window, press **C**: **nothing changes**. The label shows a red "Yazma izni yok!" ("no write permission") warning. The virtual player's Console shows NGO's error: `Write permissions (Server) for this client instance is not allowed!`. For a client to change a server variable it has to **ask** the server. That's the next lesson: **RPC**.

### Experiment 3: Late join
Shut down the client. On the host, press C to change the color and Space to raise the score. Then connect the client again. The client sees the host cube with the **right color and score**. NetworkVariable hands the current value to newcomers.

## Break it
The top-right panel has **[K]**. It applies only to that window and must be turned on **before connecting**.

1. Shut down the client. On the host, press **C** to give the host cube a non-grey color.
2. **In the client window**, first press **[K]** (the panel should say "KAPALI" = off), then press **Client**.
3. In the client window, the host cube is **grey**. But the label shows the right `colorIndex`! The value arrived, but nobody applied it: `OnValueChanged` doesn't run for the initial value.
4. Press **C** on the host once more: the color is fixed on the client, because this time there was a real **change** and `OnValueChanged` ran.
5. Shut down the client, press **[K]** to turn the setting back on, reconnect: the color is right from the start.

## Code tour
**`NetVarPlayer.cs`**
- NetworkVariables are created **where they are declared** (`readonly … = new …`). NGO finds them during spawn.
- `OnNetworkSpawn()`: subscribes to `OnValueChanged`, applies the initial color, positions the owner's cube.
- `OnNetworkDespawn()`: unsubscribes.
- `Update()`: only the owner reads keys. On C it checks `CanClientWrite` to show the warning, then tries the write anyway so you see NGO's error.
- `OnGUI()`: the label.

**`NetVarLessonPanel.cs`**: a plain `MonoBehaviour`. It runs before connecting too, so it holds the [K] setting.

**Prefab:** `NetworkObject` + `NetworkTransform` (Owner) + `NetVarPlayer`.

## Pitfalls
- Relying only on `OnValueChanged`: late joiners see the wrong state. Apply the current value once on spawn.
- Subscribing in `OnNetworkSpawn` without unsubscribing in `OnNetworkDespawn`.
- Writing a default (Server) variable on a client: error, value unchanged.
- `Owner` write permission = trusting the client. In competitive games, important values like score or health should be written by the server.
- Assigning to the variable instead of `.Value` (`score = 5` doesn't work; `score.Value = 5`).
- Using reference types like `string` or `List` directly. Use `FixedString64Bytes` and `NetworkList` instead (later lessons).

## Previous / Next
[← 1.4 – Ownership Flags & Player Movement](../../1_4_Ownership_PlayerMovement/Docs/README.md) · Next: [1.6 – RPC →](../../1_6_RPC/Docs/README.md)
