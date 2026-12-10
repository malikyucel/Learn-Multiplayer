# 2.3 – Networked Scene Management (NetworkSceneManager)

> **Module 2 – Connection & Session** · Scenes: `Scenes/2_3_Lobby.unity` (**open this one**), `2_3_ArenaA`, `2_3_ArenaB`, `2_3_Bonus` · Scripts: `Scripts/SceneLab.cs`, `SceneBall.cs`, `SceneTag.cs`, `ScenePlayer.cs` · Prefabs: `Prefabs/ScenePlayer.prefab`, `Prefabs/SceneBall.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
So far every lesson happened in a single scene. Real games move between scenes: lobby, map 1, map 2. The scene has to change **for everyone at once**: if the host goes to Arena A while the client stays in the lobby, the two players are in different worlds. In this lesson the server changes the scene and the clients follow automatically.

## Before you start
- [1.3 – NetworkObject Lifecycle](../../../Module01_NGOBasics/1_3_NetworkObject_Lifecycle/Docs/README.md): `OnNetworkSpawn` / `OnNetworkDespawn`.
- [1.7 – Spawn & Despawn](../../../Module01_NGOBasics/1_7_Spawn_Despawn/Docs/README.md): `Spawn()`.
- [1.8 – Changing Ownership](../../../Module01_NGOBasics/1_8_Ownership_Change/Docs/README.md): in-scene placed NetworkObjects.

## Key ideas
| Term | In one sentence |
|---|---|
| **NetworkSceneManager** (`nm.SceneManager`) | NGO's scene manager. Created when the network starts. The NetworkManager's **Enable Scene Management** box must be on. |
| **LoadScene(name, Single)** | Removes the old scenes and loads the new one. **Server only**; clients follow automatically. |
| **LoadScene(name, Additive)** | Adds the new scene **next to** the current one. |
| **UnloadScene(scene)** | Removes an additively loaded scene for everyone. Takes the loaded `Scene`, not its name. |
| **SceneEventProgressStatus** | What `LoadScene` returns. `Started` = it started. Anything else tells why not (`ServerOnlyAction`, `InvalidSceneName`, `SceneEventInProgress`...). |
| **OnSceneEvent** | Every scene event: `Load`, `LoadComplete`, `LoadEventCompleted`, `Unload`, `Synchronize`... |
| **Synchronize** | A client that joins **later** loads the scenes the server has open right now. |
| **destroyWithScene** | `Spawn(destroyWithScene: true)`: destroyed on a Single scene change. `false` (default): moved to the new scene. Players are `false`. |
| **DontDestroyOnLoad** | The NetworkManager puts itself here, so it survives scene changes. So do the scripts on it (ConnectionPanel, SceneLab). |

### Flow: the host goes to Arena A
```
Server: LoadScene("2_3_ArenaA", Single) → Started
        Load (server)     → players and persistent objects move temporarily to DontDestroyOnLoad
        Lobby unloads, ArenaA loads
        LoadComplete (server)
        ↓ network: "load ArenaA"
Client: Load → unloads its own Lobby, loads ArenaA → LoadComplete
        ↓ network: "done"
Server: LoadComplete (client 1)
        LoadEventCompleted → everyone finished, completed: [0,1]
```

### Scene layout
| Scene | What's in it? | Floor |
|---|---|---|
| `2_3_Lobby` | NetworkManager (+ ConnectionPanel + SceneLab), camera, light | Gray |
| `2_3_ArenaA` | Camera, light, **Arena A marker** (in-scene NetworkObject) | Blue |
| `2_3_ArenaB` | Camera, light, **Arena B marker** | Red |
| `2_3_Bonus` | Only a yellow platform + **Bonus marker** (added additively, no camera/light) | Yellow |

## How to run
1. Open the **`2_3_Lobby`** scene (not the others!). Press Play. Editor: **Host**. Virtual player: **Client**.
2. Both windows show a gray floor (the lobby). The 2.3 panel at the top right shows "Aktif sahne" (active scene) and "Yüklü sahneler" (loaded scenes).

### Experiment 1: Change the scene together
In the host panel press **Arena A (Single)**.
- **Both windows** switch to the blue floor. The cubes came along.
- Host panel, in order: `sunucu: 2_3_ArenaA YÜKLENİYOR (Single)` (server: loading), `sunucu: 2_3_ArenaA yükledi` (server: loaded), `client 1: 2_3_ArenaA yükledi`, `HERKES 2_3_ArenaA yükledi. Bitiren: [0,1]` (everyone loaded; completed: [0,1]).
- Client panel: its own loading/loaded lines and, at the end, the `HERKES ... yükledi` line the server sends. Only the server sees other clients' events.
- Console: `'Arena A işareti' spawn oldu` (Arena A marker spawned). The in-scene placed object spawned by itself when its scene loaded.

### Experiment 2: Another arena
**Arena B (Single)**: both windows turn red. Console: `'Arena A işareti' despawn oldu`, `'Arena B işareti' spawn oldu`. Single = the old scene goes away.

### Experiment 3: Add / remove a scene (Additive)
**Bonus ekle (Additive)** (add bonus): a yellow platform appears behind the arena in both windows. Panel: `Yüklü sahneler: 2_3_ArenaB, 2_3_Bonus`. The arena didn't go away; the bonus was added next to it.
**Bonus çıkar (Unload)** (remove bonus): the platform disappears from both windows.

If you press **Arena A (Single)** while the bonus is loaded, the bonus goes too: Single also removes additive scenes.

### Experiment 4: Which object leaves with the scene?
On the host press **Kalıcı top** (persistent ball, white) and **Sahneyle giden top** (ball that leaves with the scene, red). Then change arenas.
- The white ball **is still there** in the new arena. (`destroyWithScene: false`, like players.)
- The red ball **is gone**. Console: `Top despawn oldu (sahneyle gider)`.

### Experiment 5: A player who joins later
**Shutdown** the client. On the host change the arena and drop a ball or two. Then press **Client** again.
- The client's window was still in the last scene it was in (Shutdown doesn't undo the scene). When it connects it **automatically** moves to the host's current arena and sees the balls and the host.
- Client panel: `SENKRONİZASYON başladı (sonradan katıldı)` (synchronization started, joined later), then `senkronizasyon bitti` (finished). Host panel: `client 2: senkronizasyon bitti`.

## Break it
**In the client window** press **[L]**. The client tries to load Arena B by itself.
- Client panel: `KIR: client LoadScene(2_3_ArenaB) → ServerOnlyAction`
- NGO warning in the client Console: `[ServerOnlyAction][Load] Clients cannot invoke the LoadScene method!`
- No window changes scene.

Lesson: like spawning (1.7) and ownership (1.8), **changing the scene is the server's job**. If a client wants to switch scenes it asks via RPC (1.6), and the server decides.

## Code tour
**`SceneLab.cs`** (on the NetworkManager object, a plain MonoBehaviour)
- `Start`: subscribes to `OnServerStarted` / `OnClientStarted`. `nm.SceneManager` is `null` until the network starts, so we subscribe to `OnSceneEvent` at start time (`SubscribeSceneEvents`).
- `OnSceneEvent`: writes each event type to the panel. The server sees every client's `LoadComplete`; a client only sees its own.
- `LoadSingle` / `LoadBonus` / `UnloadBonus`: `LoadScene` and `UnloadScene`. Writes the returned status to the `Son:` (last) line.
- `SpawnBall`: creates a ball, writes `Persistent` before spawning, `Spawn(destroyWithScene: !persistent)`.
- `Update`: the [L] break key on the client.

**`SceneTag.cs`**: the in-scene placed markers. Logs which scene they're in when they spawn / despawn.
**`SceneBall.cs`**: `NetworkVariable<bool> Persistent` → color and label.
**`ScenePlayer.cs`**: color + WASD + `id N` label. It re-checks `Camera.main` because the camera changes with the scene.

## Pitfalls
- Using Unity's own `SceneManager.LoadScene` during a network session: only that window changes; the others stay in the old scene. Always use `nm.SceneManager.LoadScene`.
- Forgetting to add the scene to **Build Settings**: `InvalidSceneName` and an error in the Console.
- **Reloading the scene that contains the NetworkManager**: you get a second NetworkManager. That's why there's no "back to lobby" button. Usually the NetworkManager lives in a separate startup scene that's never loaded again.
- Starting a scene event before the previous one finished: returns `SceneEventInProgress`; the second one doesn't happen.
- Putting a camera and a light in an additive scene: you end up with two cameras, two lights.
- Spawning an object that should leave with the scene using `destroyWithScene: false` (or the other way round).
- Grabbing `Camera.main` once and keeping it: the old camera is destroyed when the scene changes.

## Previous / Next
[← 2.2 – Disconnects](../../2_2_Disconnect_Reconnect/Docs/README.md) · Next: [2.4 – Player names: your own data types →](../../2_4_Player_Names/Docs/README.md) · [All lessons](../../../README.md)
