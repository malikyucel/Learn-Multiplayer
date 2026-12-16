# 3.4 – Physics: NetworkRigidbody

> **Module 3 – Gameplay** · Scene: `Scenes/3_4_NetworkRigidbody.unity` · Scripts: `Scripts/PhysicsPlayer.cs`, `Scripts/NetBall.cs`, `Scripts/LocalBall.cs` · Prefabs: `Prefabs/PhysicsPlayer.prefab`, `Prefabs/NetBall.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
We saw in the 3.3 notes: animation gives the same result on every machine, physics doesn't. Tiny decimal differences, the order of collisions... Even if two machines push the same ball the same way, after a while it ends up in different places.

The fix: **one machine** runs the physics, the others only receive the **result** (position). `NetworkRigidbody` sets this up:
- On the machine with authority (here, the server) the Rigidbody works normally: gravity, collisions, forces.
- On the others the Rigidbody is made **kinematic**: physics off, position comes from NetworkTransform.

## Before you start
- [1.4 – Ownership and Player Movement](../../../Module01_NGOBasics/1_4_Ownership_PlayerMovement/Docs/README.md): NetworkTransform.
- [3.1 – Server-Authoritative Movement](../../3_1_Server_Authoritative_Movement/Docs/README.md): Server authority, send input via RPC.
- [3.3 notes](../../3_3_NetworkAnimator/Docs/StudentNotes.tr.md) (Turkish): "Send the cause or the result?"
- Unity Rigidbody basics: `AddForce`, `isKinematic`, `FixedUpdate`.

## Key ideas
| Term | In one sentence |
|---|---|
| **Rigidbody** | Unity's physics component. Gravity, collisions, forces. |
| **Kinematic** (`isKinematic`) | Physics can't push this body and forces do nothing. But code can move it, and it pushes others (like a bulldozer). |
| **NetworkRigidbody** | Goes next to NetworkTransform + Rigidbody. Physics on for the authority, kinematic everywhere else. |
| **Auto Update Kinematic State** | When on, NetworkRigidbody picks the kinematic state. **Off** on the player, so the player stays kinematic everywhere. |
| **Use Rigid Body For Motion** | NetworkTransform applies position through the Rigidbody (`MovePosition`), so the kinematic player pushes balls properly. |
| **Unnetworked ball** | The gray ball. No NetworkObject; every machine simulates it on its own. Used for the Break step. |

### Who simulates what?
```
                     HOST (server)                    CLIENT
Yellow balls         physics ON, simulates            kinematic, position from network
Players              kinematic, position from owner   kinematic, position from owner
Gray ball (local)    simulates itself                 simulates itself   ← two separate worlds!

Client [Space]:  KickRpc ──► Server: AddForce on nearby yellow balls ──► new positions to everyone via NetworkTransform
```

## How to run
1. Open `Scenes/3_4_NetworkRigidbody.unity`. Press Play. **Host** in the editor, **Client** in the virtual player.
2. The arena has 5 yellow balls (networked) and 1 gray ball (unnetworked).
3. The panel shows whether this window simulates the networked balls: the host says **BURADA hesaplanıyor** (simulated here), the client **kapalı (kinematik)** (off, kinematic).

### Experiment 1: Push the balls
- Walk into the yellow balls in either window: they get pushed and bounce off the walls.
- In the other window the balls go to **the same places**, because only the server runs their physics.
- Push with your own player on the client: the ball moves after a tiny delay. On the client the ball is kinematic: the server pushes it and you see the result.

### Experiment 2: Kick (RPC)
- Next to yellow balls press **[Space]**: nearby balls fly.
- On the client the panel's `Gönderilen tekme` (kicks sent) and `sunucu uyguladı` (applied by server) go up, plus a line like `Sunucu 2 topa tekme uyguladı` (server kicked 2 balls).
- Same flow as 3.1: the client says "I kicked", the server applies the force. The server doesn't take the kick position from the client; it uses the player's position **it knows**.
- **[R]**: puts the networked balls back at their start (for everyone).

## Break it
### Break 1: Unnetworked ball (every machine simulates on its own)
1. Walk into the gray ball, or press **[Space]** next to it.
2. Compare the two windows: the gray ball shows `AĞSIZ (x, z)`. The values **differ**.
3. The kick is the clearest: in the kicker's window the gray ball flies; in the other window it **stays put**. The kick code ran only on that machine.
4. Even pushing creates a difference: the other player arrives slightly late on your screen (interpolation), so it hits the gray ball at a different moment and spot. The gap grows and never closes.
5. **[T]** resets the gray ball in that window only. Press it in both windows, then try again.

### Break 2: Apply the kick locally, without an RPC
1. In the **client**, press **[K]**: `Tekme: YEREL, RPC yok (KIR)`.
2. Press **[Space]** next to yellow balls: none of them move. Console: `[3.4] Yerel tekme: ... Client'ta toplar kinematik: kıpırdamazlar.`
3. Why: on the client the yellow balls are kinematic, and `AddForce` does nothing to a kinematic body. NetworkRigidbody already stops the client from moving the balls on its own.
4. Try the same in the **host**: the balls fly there and the client sees it too. The host is the server; the balls aren't kinematic there. A "local" kick only works on the authority.
5. Press **[K]** again to go back to the RPC.

Lesson: physics needs one referee. If everyone simulates on their own (gray ball), the worlds drift apart. A machine that isn't the referee can only **ask** the referee (RPC).

## Code tour
**`PhysicsPlayer.cs`** (player)
- `OnNetworkSpawn`: makes the Rigidbody kinematic everywhere.
- `FixedUpdate` (owner): moves with `body.MovePosition`. A kinematic body moved in the physics step with `MovePosition` pushes what it hits properly.
- `Kick`: always pushes the gray ball **locally**. With [K] off it sends `KickRpc`; with [K] on it also tries a local `AddForce` on the yellow balls.
- `KickRpc` (server): uses the player's server-side position, pushes nearby `NetBall`s, tells the owner the result with `ReportKickRpc`.
- `ResetBallsRpc` ([R]): the server resets the balls.

**`NetBall.cs`** (yellow ball): an in-scene placed NetworkObject. `All` list, `SimulatesHere` (= `!isKinematic`), `ServerReset` (`NetworkRigidbody.SetPosition` / `SetLinearVelocity`).

**`LocalBall.cs`** (gray ball): a plain Rigidbody. Nothing network-related.

**Prefabs**
- `PhysicsPlayer`: NetworkTransform (**Owner**), Rigidbody (kinematic, no gravity), NetworkRigidbody (Use Rigid Body For Motion **on**, Auto Update Kinematic State **off**), BoxCollider.
- `NetBall`: NetworkTransform (**Server**, scale sync off), Rigidbody, NetworkRigidbody (Use Rigid Body For Motion **on**), SphereCollider.

## Pitfalls
- Using Rigidbody + NetworkTransform without NetworkRigidbody: physics runs on the client too while NetworkTransform writes the position. They fight; the ball jitters or falls.
- Calling `AddForce` on the client and expecting it to work: the ball is kinematic there (Break 2). Ask the server with an RPC.
- Putting NetworkRigidbody on the player and leaving Auto Update Kinematic State on: physics turns on for the owner, and balls push the player around and knock it over.
- Moving the player with `transform.position`: the kinematic body teleports, gives no velocity to balls, and pushes are harsh. Use `FixedUpdate` + `MovePosition`.
- A ball the client pushes moves after a short delay: the server pushes it and sends the result back. Fast games need prediction here too (3.2), which is much harder with physics.
- Many physics objects = many NetworkTransform updates. Resting balls send nothing, but if they all move, traffic grows.

## Previous / Next
[← 3.3 – NetworkAnimator](../../3_3_NetworkAnimator/Docs/README.md) · Next: [3.5 – Object pooling →](../../3_5_Object_Pooling/Docs/README.md) · [All lessons](../../../README.md)
