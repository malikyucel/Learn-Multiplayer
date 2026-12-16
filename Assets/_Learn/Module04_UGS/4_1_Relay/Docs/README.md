# 4.1 – Relay: Connect Over the Internet Without Opening Ports

> **Module 4 – Playing Over the Internet (Unity Gaming Services)** · Scene: `Scenes/4_1_Relay.unity` · Script: `Scripts/RelayPanel.cs` · Player prefab: `ScorePlayer.prefab` from 2.5 (just a walking cube)
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
So far the client always connected to `127.0.0.1`, i.e. **its own computer**. To play with a friend over the internet there are two walls:
1. You need your friend's **IP address**. Home IPs change, and sharing them isn't safe.
2. The home **router** doesn't let incoming connections in. The host would need to **open a port**. Most people don't know how or can't.

**Relay** gets past both: a Unity server on the internet sits in the middle as a **mail carrier**. Both host and client connect **outward** to Relay (routers allow that). Relay carries packets from one to the other. Instead of an IP, you share a **6-letter join code**.

The best part: the rest of NGO **doesn't change at all**. RPCs, NetworkVariables, spawning... all the same. Only the path of the packets changes.

## Before you start
- [1.1 – NetworkManager and Start Modes](../../../Module01_NGOBasics/1_1_NetworkManager_StartModes/Docs/README.md): StartHost / StartClient, UnityTransport, address and port.
- **Unity account and cloud project:** this project is already linked to a Unity Cloud project (Edit > Project Settings > Services). Relay doesn't work without it.
- **Package:** `com.unity.services.multiplayer` (Relay + Authentication + Lobby/Sessions all in one). Added to the project in this lesson.

## Key ideas
| Term | In one sentence |
|---|---|
| **UGS (Unity Gaming Services)** | Unity's online services: Relay, Lobby, Authentication... with a free usage quota. |
| **`UnityServices.InitializeAsync`** | Starts UGS. Once, before anything else. |
| **Anonymous sign-in** | `SignInAnonymouslyAsync`: an automatic player account with no password. Relay wants to know "who's asking?". |
| **Profile** | Lets one computer have several anonymous players. In Multiplayer Play Mode each window gets its own profile. |
| **Allocation** | The host asks Relay "reserve me a room, at most 3 people will join". `CreateAllocationAsync(3)`. |
| **Join code** | The room's 6-letter name. `GetJoinCodeAsync`. You give this to your friend. |
| **JoinAllocation** | The client joins the room with the code. `JoinAllocationAsync(code)`. |
| **`SetRelayServerData`** | Tells the transport "don't connect directly, go through this Relay server". **Forget it** and Relay is wasted (Break it). |
| **DTLS** | Encrypted UDP. The protocol we use with Relay (`"dtls"`). |

### Flow
```
HOST                                          RELAY (Unity's server)                       CLIENT
InitializeAsync + anonymous sign-in                                                       InitializeAsync + anonymous sign-in
CreateAllocationAsync(3) ──────────────────►  room reserved
GetJoinCodeAsync ──────────────────────────►  code: "K7P2QX"
SetRelayServerData(allocation)
StartHost ── connect outward ──────────────►  ◄────────────── connect outward ──────────  JoinAllocationAsync("K7P2QX")
                                                                                         SetRelayServerData(join)
                                                                                         StartClient
            ◄═════════ all NGO messages travel through Relay ═════════►
```

## How to run
1. Open `Scenes/4_1_Relay.unity`. Press Play. In both windows wait for the top line to say `Giriş yapıldı. Oyuncu kimliği: ...` (signed in, player id) – a second or two. The two ids must be **different**.
2. **In the editor (host)**: **Host (Relay)**. A large `Katılma kodu: XXXXXX` (join code) appears. Press **Kodu kopyala** (copy code).
3. **In the virtual player (client)**: **Paste** (or type the code), then **Client (Relay) – katıl** (join).
4. Walk with WASD. Everything works like in earlier lessons.

> **If you get an error:** if the console shows a Relay error like "forbidden / not enabled / 403", Relay isn't enabled for this cloud project. In a browser go to cloud.unity.com → the **Learn Multiplayer** project → **Relay** → enable it. The free quota is plenty for this lesson.

### Experiment 1: See what changed
- The panel shows **Transport'un kullandığı adres** (address the transport uses) and **Relay sunucusu** (Relay server): no more `127.0.0.1`. Both windows are connected to the same Relay server on the internet, not to each other.
- On the client, **Ping (RTT)**: it was 0–1 ms in earlier lessons. Now it's tens of ms. Packets leave your computer, go to the server on the internet and come back. That's Relay's price: some latency.
- Compare with the latency experiments in 3.2: there we added latency by hand, here it's real.

### Experiment 2: Really over the internet (optional)
- Make a build: File > Build Profiles. In the scene list tick only `4_1_Relay` (the first scene is the one that opens). Build for Windows.
- Send the build to a friend. You Host in the editor and give them the code. They open the build and join with the code.
- You didn't open a port or share an IP. Just 6 letters.

## Break it
### Break 1: Forget to give Relay data to the transport
1. Start the host normally (get the code).
2. In the **client**, tick **"KIR: client Relay verisini transport'a vermeyi unutsun"** (forget to give Relay data to the transport). Paste the code and **join**.
3. `JoinAllocationAsync` **succeeds**: a spot was reserved on Relay. But the client tries `127.0.0.1:7777`. Console: `[4.1] KIR: Relay verisi transport'a verilmedi...`
4. The panel counts `Bağlanıyor... X sn` (connecting), then the connection drops. Nobody is listening there: the host is waiting on Relay, not on 7777.
5. Lesson: joining Relay alone does nothing. You also have to tell the **transport** to use Relay (`SetRelayServerData`). Two separate steps.
6. Shutdown, untick the box, try again.

### Break 2: Wrong code
1. In the **client**, press **"KIR: yanlış kodla katıl (XXXXXX)"** (join with a wrong code).
2. Panel: `KOD BULUNAMADI: 'XXXXXX'...` (code not found). Relay doesn't know such a room (`RelayExceptionReason.JoinCodeNotFound`).
3. The same happens with an old code after the host closes the game. A code is valid only while the room is open.

## Code tour
**`RelayPanel.cs`** (replaces the scene's ConnectionPanel, on the NetworkManager object)
- `SignIn`: a separate profile per window (from `Application.dataPath`), `UnityServices.InitializeAsync`, `SignInAnonymouslyAsync`.
- `HostWithRelay`: `CreateAllocationAsync(3)` → `GetJoinCodeAsync` → `transport.SetRelayServerData(allocation.ToRelayServerData("dtls"))` → `StartHost`.
- `JoinWithRelay`: `JoinAllocationAsync(code)` → `SetRelayServerData(join.ToRelayServerData("dtls"))` → `StartClient`. `JoinCodeNotFound` is caught separately.
- `async void` + `await`: so the game doesn't freeze while waiting for an answer from the internet. When the answer arrives, the code continues where it left off.

## Pitfalls
- Calling Relay before `InitializeAsync` / sign-in has finished: error. The buttons stay disabled until sign-in finishes.
- Forgetting `SetRelayServerData` (Break 1).
- Getting an allocation and not calling `StartHost` for a long time: Relay closes an idle room within seconds. Start right after reserving.
- Host and client picking different protocols (one `dtls`, the other `udp`): they can't connect. Both must match.
- Not giving profiles in Multiplayer Play Mode: both windows sign in with the **same** anonymous account. In a real game each computer is separate so it's fine, but it causes confusion when testing.
- Starting a **Server** (no host) with Relay is possible too, but then the server is just another computer connecting to Relay. For a real "dedicated server" see 4.3.
- After installing the package, `Burst failed to compile the function pointer SendCallback`: the package also upgraded Burst, and Unity only loads the new Burst after an editor **restart**. You get a code (Relay works) but the transport can't open. Fix: close and reopen Unity.
- Relay isn't free, it's **quota-based**: usage above a monthly amount is paid. A lesson is far below the quota.

## Previous / Next
[← 3.5 – Object Pooling](../../../Module03_Gameplay/3_5_Object_Pooling/Docs/README.md) · Next: [4.2 – Lobby / Sessions →](../../4_2_Sessions/Docs/README.md) · [All lessons](../../../README.md)
