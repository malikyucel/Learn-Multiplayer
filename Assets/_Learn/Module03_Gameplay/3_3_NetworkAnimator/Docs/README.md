# 3.3 – NetworkAnimator

> **Module 3 – Gameplay** · Scene: `Scenes/3_3_NetworkAnimator.unity` · Script: `Scripts/AnimPlayer.cs` · Prefab: `Prefabs/AnimPlayer.prefab` · Animations: `Animations/` (4 clips + `AnimPlayer.controller`)
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
So far we only synced **position** (NetworkTransform). But a walking player should also look like it's walking, and when it jumps everyone should see the jump. Animation has to travel over the network too.

`NetworkAnimator` does this: it watches the owner's **Animator** and sends changed **parameters** and **state transitions** to everyone. The other machines play the same animation themselves.

Key idea: the animation itself (frames, bones) does **not** travel. Only small facts like "Speed is now 1" or "Jump was pressed". Every machine plays the animation locally.

## Before you start
- [1.4 – Ownership and Player Movement](../../../Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.md): `IsOwner`, NetworkTransform (Owner).
- [3.1 – Server-Authoritative Movement](../../3_1_Server_Authoritative_Movement/Docs/README.md): Server vs Owner authority.
- Unity Animator basics: Animator Controller, states, parameters, transitions.

## Key ideas
| Term | In one sentence |
|---|---|
| **Animator Controller** | Which animation plays in which state and how states connect: a flowchart. `Animations/AnimPlayer.controller`. |
| **State** | One animation: `Idle` (breathing), `Walk` (bouncy walk), `Jump`, `Spin`. |
| **Parameter** | A variable that picks transitions. `Speed` (float), `Jump` and `Spin` (trigger). |
| **Trigger** | A one-shot parameter: "pressed" once, reset by the Animator when the transition happens. |
| **NetworkAnimator** | Watches the Animator and sends what changed. Sits next to the Animator on the prefab. |
| **Authority Mode** | Who sends? **Owner**: the owner changes its own Animator and NetworkAnimator sends it. **Server**: only the server's changes are sent. This lesson uses **Owner**, because movement is Owner too (NetworkTransform). |
| **`EnableParameterSynchronization`** | Turns sending one parameter on/off. Used in the Break step. |

### Flow
```
Owner (pressing WASD):
  animator.SetFloat("Speed", 1)            ← write to the Animator as usual
  NetworkAnimator: "Speed changed (0 → 1)" → send to everyone
  Animator: Speed > 0.1 → Idle to Walk (on the owner's screen)

Others:
  NetworkAnimator message arrives → Speed = 1 in their own Animator
  Their own Animator: Speed > 0.1 → Walk                → same animation, on their own machine

Owner [Space]:
  netAnimator.SetTrigger("Jump")           ← trigger goes THROUGH NetworkAnimator
  → Jump in the owner's Animator + "Jump" to everyone → every copy jumps
```

### Why triggers go through NetworkAnimator
Float, int and bool are **lasting** values: NetworkAnimator checks "did it change?" every frame and sees it. A trigger lasts a moment: the Animator resets it right after the transition. So NGO gives triggers their own path: `networkAnimator.SetTrigger`. Simple rule:
- float / int / bool → `animator.SetFloat` / `SetInteger` / `SetBool`
- trigger → `networkAnimator.SetTrigger`

## How to run
1. Open `Scenes/3_3_NetworkAnimator.unity`. Press Play. **Host** in the editor, **Client** in the virtual player.
2. Put the two windows side by side. Each cube shows `Speed=...`: the value the Animator **in that window** sees.
3. The small bump on the front of the cube is its nose. It makes the Spin visible.

### Experiment 1: Walking (float parameter)
- Walk with WASD in either window. The cube bounces and wobbles (Walk). When you stop it breathes gently (Idle).
- Look at the other window: the same cube plays Walk there too. The `Speed` label matches in both windows.

### Experiment 2: Jump and spin (triggers)
- **[Space]**: the cube jumps. **[E]**: it spins around.
- The same happens in the other window. Press while walking: right after the jump it goes back to Walk.
- The panel's `Gönderilen trigger` (triggers sent) count goes up.

### Experiment 3: Information travels, not animation
- In the Inspector, select a cube you don't own (e.g. the client's cube in the host window), and open the Animator window (Window > Animation > Animator).
- As the owner walks you see Idle ↔ Walk transitions there too. Every machine plays the animation **itself**; only parameters came over the network.

## Break it
### Break 1: Don't send Speed
1. In one window, **while standing still**, press **[K]**: `Speed ağa gidiyor mu: HAYIR (KIR)`.
2. Walk: in your window the cube plays Walk. In **the other window** the cube slides but plays **Idle**, like skating on ice. The label shows `Speed=0`.
3. Why: position travels through NetworkTransform, but `Speed`, which picks the animation, doesn't. They are separate; both must be synced.
4. Press **[K]** again: Walk starts in the other window too.

### Break 2: Touching someone else's Animator directly
1. **[B]**: your code calls `animator.SetTrigger("Jump")` directly on the other players' Animators.
2. In **this window** they jump. Look at the other window: **nobody jumped**. Console: `[3.3] Başkalarının Animator'ına doğrudan Jump verdin...`
3. Why: `Animator` is a plain Unity component and knows nothing about the network. Writing to it only changes your screen. `networkAnimator.SetTrigger` wouldn't work either: you don't own that cube, so NGO silently ignores the request.

Lesson: anything that should be visible on the network must **go through the network**. Writing to the Animator directly means "only on my screen".

## Code tour
**`AnimPlayer.cs`**
- `Update` (owner only): walks with WASD, writes `animator.SetFloat("Speed", 0 or 1)`. `[Space]` / `[E]` → `netAnimator.SetTrigger(...)`.
- `[K]` → `netAnimator.EnableParameterSynchronization(SpeedHash, ...)`.
- `PokeOthersWrongWay` ([B]): sets a trigger directly on the other cubes' Animators (the wrong way).
- `Animator.StringToHash("Speed")`: turn the parameter name into a number once instead of comparing strings every frame.

**Prefab `AnimPlayer.prefab`**
- Root: NetworkObject, NetworkTransform (**Owner**), Animator (controller `AnimPlayer.controller`, Apply Root Motion off), NetworkAnimator (**Owner**, Animator field = the root Animator), AnimPlayer.
- Child `Body`: the visible cube. Animations move **only Body** (bounce, wobble, spin). NetworkTransform moves the root. If animation moved the root, it would fight NetworkTransform.

**`AnimPlayer.controller`**: Idle ↔ Walk (`Speed > 0.1` / `< 0.1`), Any State → Jump (`Jump` trigger), Any State → Spin (`Spin` trigger), Jump/Spin done → Idle.

## Pitfalls
- Setting a trigger with `animator.SetTrigger`: works on your screen, isn't reliably sent. Use `networkAnimator.SetTrigger` for triggers.
- Writing to the Animator on a machine that isn't the authority: it only changes there (Break 2). In Owner mode only the owner writes; in Server mode only the server.
- In Server mode, wanting a client to change animation without an RPC: what the client writes goes nowhere. In Server mode the client tells the server "jump" with an RPC and the server calls `SetTrigger`.
- Animating the root (the object NetworkTransform moves): two systems fight over one transform. Put visuals on a child.
- Root Motion: if the animation pushes the character forward (Apply Root Motion on), position comes from the animation. Combining that with NetworkTransform needs care. Keep it off to start.
- A float that changes every frame (e.g. exact speed 0.37, 0.38...) is sent every frame. Round it or only write meaningful changes if you don't need it.

## Previous / Next
[← 3.2 – Latency and Prediction](../../3_2_Latency_Prediction/Docs/README.md) · Next: [3.4 – Physics: NetworkRigidbody →](../../3_4_NetworkRigidbody/Docs/README.md) · [All lessons](../../../README.md)
