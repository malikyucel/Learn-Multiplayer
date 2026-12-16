# 3.5 – Object Pooling (lots of bullets)

> **Module 3 – Gameplay** · Scene: `Scenes/3_5_Object_Pooling.unity` · Scripts: `Scripts/BulletPool.cs`, `Scripts/Bullet.cs`, `Scripts/ShooterPlayer.cs` · Prefabs: `Prefabs/Bullet.prefab`, `Prefabs/ShooterPlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
In 1.7 we learned spawn and despawn: spawn = `Instantiate` (create a new object), despawn = `Destroy`. Four players firing 15 bullets per second means 60 creations and 60 destructions per second. Each takes some time and leaves garbage. When garbage piles up, Unity cleans it, and the game **hitches** for a moment.

The **pool** idea is simple: don't destroy the bullet, **turn it off and keep it**. When you need a new bullet, **turn one back on** and use it.

In NGO the way to do this is `INetworkPrefabInstanceHandler`: telling NGO "don't create this prefab yourself, ask me".

## Before you start
- [1.7 – Spawn and Despawn](../../../Module01_NGOBasics/1_7_Spawn_Despawn/Docs/README.md): `Spawn`, `Despawn`, the prefab list.
- [3.1 – Server-Authoritative Movement](../../3_1_Server_Authoritative_Movement/Docs/README.md): don't trust client input as-is.

## Key ideas
| Term | In one sentence |
|---|---|
| **Pool** | A list of turned-off objects waiting to be used. A `Stack` here. |
| **Prewarm** | Put 20 bullets in the pool when the game starts, so there's no `Instantiate` during play. |
| **`INetworkPrefabInstanceHandler`** | An interface with two methods: `Instantiate(...)` and `Destroy(...)`. NGO leaves creating and destroying this prefab to them. |
| **`PrefabHandler.AddHandler(prefab, handler)`** | Registers the interface with NGO. Before Host/Client starts, **on every machine**. |
| **`InstantiateAndSpawn`** | The server creates and spawns in one line. With a handler registered, the creating part goes to our `Instantiate`. |
| **Reset** | An object from the pool isn't "new"; it's an old bullet. Everything left from its previous life (timer, color, speed) must be reset. |

### Flow
```
SERVER                                                   CLIENT
FireRpc arrives
InstantiateAndSpawn(Bullet)
  → NGO: handler exists → BulletPool.Instantiate()
       anything in the pool? YES → Pop, SetActive(true)
  → Spawn ──────────── spawn message (pos + direction) ─► NGO: handler exists → BulletPool.Instantiate()
                                                             Pop from its own pool, SetActive(true)
Every frame: bullet moves forward                        Every frame: bullet moves forward (computes it itself)
1.5 s passed → Despawn(true)
  → NGO: handler exists → BulletPool.Destroy()
       SetActive(false), Push ─ despawn message ───────► BulletPool.Destroy(): SetActive(false), Push
```
The pool is **separate on every machine**: each keeps its own bullets. Only spawn and despawn messages travel, same as before. The pool doesn't change network traffic; it lightens each machine's **own work**.

### Why no NetworkTransform on the bullet?
The bullet flies straight. The spawn message already carries its start position and direction. Every machine moves it forward itself. Sending its position every frame would be wasted traffic. Per bullet, only 1 spawn and 1 despawn message travel.

## How to run
1. Open `Scenes/3_5_Object_Pooling.unity`. Press Play. **Host** in the editor, **Client** in the virtual player.
2. Walk with WASD. **Hold [Space]**: you fire 15 bullets per second in the direction you last walked.
3. The panel's "Bu bilgisayarın havuzu" (this machine's pool) counters belong to **that window's** pool. Each window counts separately.

### Experiment 1: The pool works
- Fire for a few seconds. `Uçan` (flying) stays around ~23 at most (15/s × 1.5 s).
- `Instantiate (yeni yaratılan)` (newly created) **stays at 0**: every bullet comes from the 20 prewarmed ones and their reuse.
- `Havuzdan tekrar kullanılan` (reused from pool) keeps growing. The client window does the same: the client has its own pool.
- If two players fire at once, the pool may run short. Then `Instantiate` goes up a few times, the pool grows, and after that it keeps going with no new creations.

### Experiment 2: How much does it matter?
- The panel's last line: **Ortalama süre** (average time). It compares Instantiate with taking from the pool.
- Taking from the pool is usually **tens of times** faster. Both numbers are small for one bullet, but a fight has hundreds of bullets, explosions and effects.

## Break it
### Break 1: Turn the pool off
1. In one window press **[K]**: `Havuz: KAPALI (KIR)`. Reset the counters with **[C]**.
2. Fire: `Instantiate` and `Destroy` go up with every bullet. `Havuzdan tekrar kullanılan` stays at 0.
3. With Window > Analysis > Profiler open: with the pool off, `GC Alloc` (garbage) shows up every frame; with it on, almost zero.
4. Note: [K] turns off only that window's pool. You can turn it off in the host and leave it on in the client: one creates and destroys, the other reuses. Both see the same game. The pool is a **local** optimization; the network doesn't know about it.
5. Press **[K]** to turn it back on.

### Break 2: Forget to reset what comes from the pool (the most common bug)
1. In the **host** press **[J]**: `Tekrar kullanılan mermiyi sıfırla: UNUTULDU (KIR)` (reset reused bullet: forgotten). (Only the host has this key, because the server decides when a bullet dies.)
2. Fire with the pool on. The first ~20 bullets fly normally. Then bullets **vanish right after appearing**, in both windows.
3. Why: `Bullet.OnNetworkSpawn` normally does `spawnTime = Time.time`. With the break on, it skips that for bullets from the pool. The bullet carries the `spawnTime` from its previous life, and the server says "1.5 seconds already passed" and despawns it at once.
4. Why did the first 20 work? They came from the prewarm and had never flown. The bug only shows up on **reuse**. That's why pool bugs appear "after playing for a while".
5. Press **[J]** to fix it.

Lesson: an object from the pool isn't a clean slate. Reset everything in `OnNetworkSpawn`: timers, speed, color, damage, "has it hit" flags...

## Code tour
**`BulletPool.cs`** (in the scene, an unnetworked MonoBehaviour)
- `Start`: creates 20 bullets, turns them off, puts them in the pool. Then `NetworkManager.Singleton.PrefabHandler.AddHandler(bulletPrefab, this)`.
- `Instantiate(owner, pos, rot)`: if the pool is on and has items, `Pop` + `SetActive(true)`. Otherwise `Object.Instantiate`. Times it with a `Stopwatch`.
- `Destroy(no)`: if the pool is on, `SetActive(false)` + `Push`. Otherwise `Object.Destroy`.
- `OnDestroy`: `RemoveHandler`.

**`Bullet.cs`**: `OnNetworkSpawn` resets the color and `spawnTime`. `Update`: everyone moves forward; the server checks time and arena bounds and calls `Despawn(true)`.

**`ShooterPlayer.cs`**: WASD, `FireRpc(direction)` while `[Space]` is held. The server normalizes the direction and calls `NetworkObject.InstantiateAndSpawn(prefab, NetworkManager, OwnerClientId, position, rotation)`. This code knows nothing about the pool: turning the pool on or off doesn't touch it.

## Pitfalls
- Registering the handler only on the server: when a client gets the spawn message it does a normal `Instantiate`, so the client's pool doesn't work. Register it **on every machine**.
- Registering the handler after Host/Client started: spawns that arrived before that skip the pool.
- Calling `Despawn(false)`: it means "don't destroy", the handler's `Destroy` isn't called, and the object stays on in the scene. For pooled objects call `Despawn(true)` and let the handler decide.
- Not resetting what comes from the pool (Break 2).
- Leaving pooled objects **on**: when Host starts, NGO finds active NetworkObjects in the scene and tries to spawn them. Pooled objects must always be `SetActive(false)`.
- Pooling everything: for rarely created objects like players it's needless complexity. Pools are for things created often and in large numbers: bullets, effects, damage numbers.

## Previous / Next
[← 3.4 – Physics: NetworkRigidbody](../../3_4_NetworkRigidbody/Docs/README.md) · Next: [4.1 – Relay →](../../../Module04_UGS/4_1_Relay/Docs/README.md) · [All lessons](../../../README.md)
