# 1.1 – NetworkManager & Start Modes

> **Module 1 – NGO Basics** · Scene: `Scenes/1_1_NetworkManager_StartModes.unity` · Script: `_Shared/Scripts/ConnectionPanel.cs`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
Start a network session in Netcode for GameObjects (NGO) and **see what actually happens** when you press Host, Server or Client.

## Before you start
- Basic Unity + C#.
- The idea of client–server and "host = server + player in one game" (general multiplayer background).

## Key ideas
| Term | In one sentence |
|---|---|
| **NetworkManager** | The single "network boss" in the scene (`NetworkManager.Singleton`). Starts/stops the session, tracks connected clients, ticks the network. |
| **Transport (UnityTransport)** | The "postman": turns messages into UDP packets and delivers them to `IP:port`. Assigned in `NetworkManager → Network Transport`. Swappable (e.g. Relay later) without touching game code. |
| **StartHost()** | Server **and** a player in the same process. The host's own client never touches the network; it always gets **client id 0**. |
| **StartServer()** | Server only. No player, no screen needed (dedicated server). |
| **StartClient()** | Player only. Knocks on `Address:Port` (default `127.0.0.1:7777`). |
| **Shutdown()** | Ends the session. |

### The golden rule: don't trust the return value, listen to events
`StartClient()` returning `true` means **"the attempt started"**, not "connected". The real result arrives through callbacks:

- `OnServerStarted` – server is listening
- `OnClientConnectedCallback(clientId)` – the server hears **every** client; a client hears **only itself**
- `OnClientDisconnectCallback(clientId)` – someone left or could not connect; read `NetworkManager.DisconnectReason`

### Order you will see in the logs
| Host | Client |
|---|---|
| `OnServerStarted` → `OnClientConnected(0)` → `StartHost() returned True` | `StartClient() returned True` → *(network round-trip)* → `OnClientConnected(1)` |

On a host, the events fire **before** `StartHost()` even returns (same frame), because its client connects internally.

### Useful flags
`IsServer`, `IsHost`, `IsClient` (true as soon as Start is called), `IsConnectedClient` (true only once really connected). The gap between the last two is the **"Connecting…"** state. `ConnectedClientsIds` is only valid on the server.

## How to run
1. Open the scene, press Play.
2. Use the panel (top-left): **Host / Server / Client / Shutdown**.
3. To have two players, open `Window → Multiplayer → Multiplayer Play Mode` and enable a virtual player. Host in the editor, Client in the virtual player.

## Code tour (`ConnectionPanel.cs`)
- `Start()` – subscribes to the three events; `OnDestroy()` unsubscribes.
- `StartAs(...)` – calls a Start method and logs its return value.
- `OnGUI()` – shows role, `LocalClientId`, "Connecting…" timer and connected client count.
- It is a plain `MonoBehaviour`: the code that *starts* the network is not a network object itself.

## Break it
- **Client with no server:** no exception. UnityTransport retries `MaxConnectAttempts` (60) × `ConnectTimeoutMS` (1000 ms) ≈ **60 s**, then `OnClientDisconnect` fires.
- **Close the host while a client is connected:** the client gets a disconnect with a reason like "host shutting down".

## Pitfalls
- Leaving the default timeout → the player stares at a blank screen for a minute. Shorten it:
  ```csharp
  transport.ConnectTimeoutMS = 1000;
  transport.MaxConnectAttempts = 5; // ~5 s
  ```
- Forgetting to assign the transport on NetworkManager.

## Next
[1.3 – NetworkObject & Lifecycle](../../1_3_NetworkObject_Lifecycle/Docs/README.md)
