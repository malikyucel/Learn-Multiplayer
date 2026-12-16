# 4.3 – Dedicated Server Build

> **Module 4 – Playing Over the Internet (Unity Gaming Services)** · Scene: `Scenes/4_3_Dedicated_Server.unity` · Scripts: `Scripts/ServerBootstrap.cs`, `Editor/ServerBuildMenu.cs` · Player prefab: `ScorePlayer.prefab` from 2.5
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
So far we almost always used a **Host**: one player both plays and runs the server. That has three problems:
1. **When the host leaves, the game ends** (4.2 Experiment 3).
2. **Host advantage:** the host's ping is 0. Everyone else has latency. Not fair in a competitive game.
3. **Cheating:** the server runs on the host's computer. Server-authoritative code (3.1) doesn't protect against the host, because the host owns the server itself.

A **dedicated server** solves these: the server is **not inside anyone's game**, it's a separate program. No screen, no player, it just simulates the game. In real games this program runs on a machine in a data center, and every player is a client.

In this lesson:
- We write a script that notices it's the server when the scene opens and calls `StartServer` **by itself** (no button, because there's no screen).
- We build with one click, run the server **without a window**, and connect as clients from the editor and from the build.

## Before you start
- [1.1 – NetworkManager and Start Modes](../../../Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/README.md): Host / Server / Client.
- [3.1 – Server-authoritative movement](../../../Module03_Gameplay/3_1_Server_Authoritative_Movement/Docs/README.md): server-authoritative gameplay. A dedicated server completes its meaning.
- This lesson **doesn't use Relay**: the server waits on an IP and port, and clients connect directly. (Real servers live in data centers with open ports, so they don't need Relay.)

## Key ideas
| Term | In one sentence |
|---|---|
| **Dedicated server** | A separate server program with no player and no screen. |
| **Headless** | Running without a window or graphics. |
| **`-batchmode`** | Starts a Unity program without a window. |
| **`-nographics`** | Doesn't use the GPU at all (`SystemInfo.graphicsDeviceType` = `Null`). The server can run on a machine with no display. |
| **`-logFile -`** | Writes logs (Debug.Log) to the console window instead of a file. Those logs are the server's only "screen". |
| **Command-line argument** | Like `-port 7777`. To start the same program with different settings. In code: `Environment.GetCommandLineArgs()`. |
| **Listen address `0.0.0.0`** | "Accept connections from every network card." `127.0.0.1` only accepts connections from the same computer. |
| **`targetFrameRate`** | How many frames per second the server runs. There's no screen, so without a cap it burns CPU for nothing (Break it). |
| **Dedicated Server build target** | Unity's separate build type (`UNITY_SERVER`). Strips graphics, audio, shaders. Smaller and lighter. Installed as a separate module. |

### Two ways in this project
| | Normal Windows build + `-batchmode -nographics` | Dedicated Server build target |
|---|---|---|
| Extra install | None | Unity Hub > Add modules > **Windows Dedicated Server Build Support** |
| Window / graphics | None (turned off by arguments) | None (not included) |
| Size | Includes graphics, shaders, audio (129 MB) | Those are stripped (120 MB in this project) |
| Same exe can be a client | **Yes** | No, server only |
| Menu | **Learn > 4.3 Build Windows (server + client)** | **Learn > 4.3 Build Windows Dedicated Server (modül gerekli)** |

The lesson starts with the first way (no module needed). The second way is in the **"What to look at in a Dedicated Server build"** section below. The code works the same for both (`ServerBootstrap` recognizes both).

## How to run
1. Menu **Learn > 4.3 Build Windows (server + client)**. The build takes a few minutes. When it's done the `Builds/4_3_Windows` folder opens.
2. Double-click **`Server.bat`**. A black console window opens; no Unity window. Logs:
   ```
   [SERVER 15:28:35] Sunucu başlatılıyor. Port=7777  batchmode=True  grafik=Null  dedicated build=False
   [SERVER 15:28:40] Çalışıyor 5 sn | kare/sn=30 | oyuncu=0 | C# bellek=1 MB
   ```
   (Starting server... / Running 5 s | frames/s=30 | players=0 | C# memory.) The server writes a "heartbeat" line every 5 seconds.
3. **In the editor** open `Scenes/4_3_Dedicated_Server.unity`, Play, **Client**. The server window shows `Oyuncu bağlandı: id=1 toplam=1` (player connected, total=1).
4. Open another client with **`Client.bat`** (windowed, separate program). Press **Client** there too. `toplam=2`. Both see two cubes; walk with WASD.
5. To stop the server press **Ctrl+C** in the console window, or close it.

> Windows Firewall may ask to "allow access". If you only test on the same computer it works without allowing. To connect from another computer on the network, allow it.

### Experiment 1: The server has no player
- With a host, the host had its own cube too. Here the server started with `StartServer`: **no cube**. Only the clients' cubes are in the scene.
- Both clients play with the same latency. No "host advantage".

### Experiment 2: Players come and go, the server stays
- Stop the editor client (exit Play). Server: `Oyuncu ayrıldı ... toplam=1` (player left). The other client keeps playing.
- Close both. The server keeps running, logging `oyuncu=0`. You can reconnect. That wasn't possible with a host.

### Experiment 3: Another computer on the same network (optional)
- Find the server computer's local IP (`ipconfig` in PowerShell, e.g. `192.168.1.34`).
- The address the client connects to: NetworkManager object > **Unity Transport** > **Address**. Set it to the server's IP and build, copy the `Builds/4_3_Windows` folder to the other computer, open it with `Client.bat`, press **Client**.
- It can connect because the server listens on `0.0.0.0`. If it listened on `127.0.0.1` it would only accept connections from its own computer.

## Break it: remove the frame cap
1. Close any running server. Double-click **`Server_NoCap_KIR.bat`** (same program, with the `-nocap` argument).
2. Log:
   ```
   [SERVER] KIR: -nocap. Kare sınırı KAPALI. Görev Yöneticisi'nde CPU kullanımına bak.
   [SERVER] Çalışıyor 5 sn | kare/sn=31806 | oyuncu=0
   ```
   **~30,000 frames per second instead of 30**. Even with nobody connected.
3. **Task Manager** (Ctrl+Shift+Esc) → `LearnMultiplayer.exe`: high CPU usage. Compare with the normal `Server.bat`: almost zero.
4. Why: in a game with a screen, the frame rate is usually limited by the display (vSync). A server with no screen has no such limit, so the Update loop spins as fast as it can. Spinning that fast doesn't make the game better: NGO only sends `TickRate` packets per second anyway (default 30).
5. In real life one machine runs dozens of servers. If one eats a whole core, the others slow down, and the rented server bill goes up. Lesson: **always set `Application.targetFrameRate` on a server**, usually equal to the TickRate.

## What to look at in a Dedicated Server build
After installing the module (Unity Hub > Add modules > **Windows Dedicated Server Build Support**, then **restart Unity**), use the menu **Learn > 4.3 Build Windows Dedicated Server (modül gerekli)**. The build goes to `Builds/4_3_DedicatedServer`. Start it with **Server.bat**. Results measured in this project:

| | Normal build (`-batchmode -nographics`) | Dedicated Server build |
|---|---|---|
| First log line | `batchmode=True grafik=Null dedicated build=False` | `batchmode=True grafik=Null dedicated build=True` (**True**) |
| Starting | **Must** pass `-batchmode -nographics` | Opens without a window even with no arguments. It's a console program. |
| Total size | 129 MB | 120 MB |
| Texture files (`*.resS`) | ~7.4 MB | **None** (stripped) |
| With no frame cap (`-nocap`) | ~32,000 frames/s | ~38,000 frames/s. **Dedicated Server doesn't cap the frame rate either.** |

Key points:
1. **The size difference is small in this project.** What gets stripped is graphics and audio data (textures, shaders, sounds). Here the textures are a few MB. Most of the rest is the engine (`UnityPlayer.dll` ~35 MB) and C# code (`Managed` ~39 MB, all packages included). In a real game textures and audio are gigabytes. Then the difference is huge: the server starts faster and uses less RAM.
2. **`targetFrameRate` is still your job.** The Dedicated Server target doesn't cap frames automatically (measured: ~38,000 frames/s). The setting in `ServerBootstrap` is required.
3. **Split code with `UNITY_SERVER`.** Code inside `#if UNITY_SERVER ... #endif` goes **only** into the server build, code inside `#if !UNITY_SERVER` only into the client. Use it to keep server-only checks (cheat validation, secret settings) out of the client build entirely. Code that isn't in the player's exe can't be read or modified.
4. **Server and client are now two separate builds.** The Dedicated Server exe can't be opened as a client. Players get the normal build; the server machine gets the Dedicated Server build.
5. **The same port can't be opened twice.** While preparing this lesson a server was already running on 7777, and the new one said `StartServer BAŞARISIZ` (failed). With `-port 7778` it worked. Several servers on one machine = a different port for each.
6. At startup you may see `Built-in Resource Error: dereference potentially before ...` lines. Harmless warnings because the graphics data was stripped.

## Code tour
**`ServerBootstrap.cs`** (on the NetworkManager object, next to ConnectionPanel)
- `IsServerProcess`: `UNITY_SERVER` (Dedicated Server build) **or** `Application.isBatchMode` **or** the `-server` argument. Otherwise it does nothing; in the editor and in client builds the normal ConnectionPanel works.
- `Start`: reads the `-port` argument, `SetConnectionData("127.0.0.1", port, "0.0.0.0")`, `targetFrameRate`, logs connection events, `StartServer`. On failure `Application.Quit(1)` so the server doesn't stay half-open.
- `Update`: every 5 seconds logs frames/s, player count and memory.

**`Editor/ServerBuildMenu.cs`**
- Builds only the 4.3 scene for Windows with `BuildPipeline.BuildPlayer`. `subtarget`: `StandaloneBuildSubtarget.Player` (normal) or `Server` (Dedicated Server).
- Writes `Server.bat`, `Server_NoCap_KIR.bat`, `Client.bat` into the build folder. Look at the arguments inside them.

## Pitfalls
- Relying on `Camera`, `Input`, UI and similar on the server. It has no screen or keyboard. Keep game logic separate from visuals.
- Not setting `targetFrameRate` (Break it).
- Leaving the listen address at `127.0.0.1`: the server only accepts connections from its own computer.
- Opening two servers on the same port: the second one says `StartServer BAŞARISIZ` (failed). Give a different port: `-port 7778`.
- `Debug.Log` spam on the server: logs go to disk/console, and hundreds of lines per second slow the server down.
- Here the client exe can also be started as a server. The Dedicated Server build target is the cleaner way to separate server code from the client.
- In the real world the server has to live somewhere: a server you rent yourself (VPS) or a game server hosting service. If it runs on Linux, the build target is **Linux Dedicated Server**.

## Previous / Next
[← 4.2 – Lobby / Sessions](../../4_2_Sessions/Docs/README.md) · Last lesson of this curriculum · [All lessons](../../../README.md)
