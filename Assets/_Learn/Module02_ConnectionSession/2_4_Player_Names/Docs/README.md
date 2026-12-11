# 2.4 – Player Names: FixedString and INetworkSerializable

> **Module 2 – Connection & Session** · Scene: `Scenes/2_4_Player_Names.unity` · Scripts: `Scripts/PlayerCard.cs`, `Scripts/NamePlayer.cs` · Prefab: `Prefabs/NamePlayer.prefab`
> 🇹🇷 Türkçesi: [README.tr.md](README.tr.md)
> 📝 Student notes (Turkish): [StudentNotes.tr.md](StudentNotes.tr.md)

## Goal of this lesson
So far we've only sent simple things over the network: `int`, `float`, `bool`, `Vector3`. A player's **name** is text. And if we want to send the name and the color **together**, we need our own data type. In this lesson you learn two things:
1. Use **`FixedString32Bytes`** instead of `string` to send text.
2. Make your own `struct` sendable: **`INetworkSerializable`**.

## Before you start
- [1.5 – NetworkVariable](../../../Module01_NGOBasics/1_5_NetworkVariable/Docs/README.md): `Value`, `OnValueChanged`, only the server writes.
- [1.6 – RPC](../../../Module01_NGOBasics/1_6_RPC/Docs/README.md): `[Rpc(SendTo.Server)]`.
- [2.1 – Connection Approval](../../2_1_Connection_Approval/Docs/README.md): don't trust what the client sends.

## Key ideas
| Term | In one sentence |
|---|---|
| **FixedString32Bytes** | Text with a fixed size. 32 bytes of room, 3 go to the length and a trailing zero byte, so **at most 29 bytes** of text fit. There are also 64, 128, 512 and 4096-byte versions. |
| **Bytes ≠ letters** | Text is stored as UTF-8. English letters are 1 byte, **Turkish letters (ç ğ ı ö ş ü) are 2 bytes**. "Ali" = 3 bytes, "Ağır" = 6 bytes. |
| **CopyFromTruncated** | Copies text into a FixedString. **Cuts off** what doesn't fit, no error. Returns `CopyError.Truncation` if it cut. |
| **new FixedString32Bytes(text)** | Throws **ArgumentException** in the editor if the text doesn't fit. (The break step.) |
| **INetworkSerializable** | An interface that tells NGO "write me like this, read me like this". One method: `NetworkSerialize`. Works in NetworkVariables and as an RPC parameter. |
| **NetworkSerialize** | The same method runs when sending (writing) and receiving (reading). The **order** of the fields must be the same on both sides. |
| **IEquatable** | A NetworkVariable uses `Equals` to check whether the new value is the same as the old one. If it is, nothing is sent. |

### Our own type: PlayerCard
```csharp
public struct PlayerCard : INetworkSerializable, IEquatable<PlayerCard>
{
    public FixedString32Bytes Name;  // name
    public byte ColorIndex;          // color number (0-4)

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Name);        // name first
        serializer.SerializeValue(ref ColorIndex);  // then color
    }
    ...
}
```

### Flow: a player changes their name
```
Owner:   types a name + picks a color + "Gönder" (send)
         card.Name.CopyFromTruncated(text)   → what doesn't fit is cut off
         SetCardRpc(card)                    → the card goes to the server (written by NetworkSerialize)
Server:  empty name? → "Oyuncu N" · valid color number? → fix it
         Card.Value = card                   → the NetworkVariable changed
         ↓ network (to everyone, late joiners too)
Everyone: OnValueChanged → the name above the head and the cube's color change
```

## How to run
1. Open `Scenes/2_4_Player_Names.unity`. Press Play. Editor: **Host**. Virtual player: **Client**.
2. Each cube shows `Oyuncu 0 (id 0)`, `Oyuncu 1 (id 1)` above it ("Oyuncu" = player). The server gave these names.
3. The panel at the top right is **your** card. Each window only shows the panel for its own player.

### Experiment 1: Change your name and color
On the client type a name (e.g. `Ali`), press **Yeşil** (green), then **Gönder** (send) or Enter.
- In both windows the client cube shows `Ali` and turns green.
- Host Console: `[2.4] Oyuncu 1: kart değişti Oyuncu 1 (renk 1) → Ali (renk 2)` (card changed).
- Name and color went as **one package**: both changed at the same time.

### Experiment 2: Byte count
Look at the line under the text box: `Bayt: 3 / 29 (harf: 3)` (bytes / letters).
- Type `Ali`: 3 letters, 3 bytes.
- Type `Çağrı`: 5 letters, **8 bytes** (Ç, ğ, ı are 2 bytes each).
- Type 15 × `ğ`: 15 letters, 30 bytes → `← SIĞMAZ` (doesn't fit). **Gönder**: the panel says `Ad 29 bayta sığmadı, kesildi` (cut off). The cube shows 14 × `ğ`. No half letters: the cut happens on a letter boundary.

### Experiment 3: Send the same card again
Change nothing and press **Gönder** again.
- Host Console: `Sunucu: oyuncu 1 aynı kartı gönderdi, değişiklik yok → ağa bir şey gitmez` (same card, nothing sent).
- We check this ourselves in code. But even without it, the NetworkVariable compares with `Equals` and doesn't send an unchanged value. That's why we wrote `IEquatable`.

### Experiment 4: A player who joins later
**Shutdown** the client. On the host change your name and color. Press **Client** again.
- The new client immediately sees the host's **current** name and color. The card is a NetworkVariable, so it arrives with the spawn (1.5).
- The client joined with a new id, so its name is `Oyuncu 2` again: the server gives every new player a default name.

## Break it
1. On the client type a name longer than 29 bytes (e.g. 15 × `ğ`). The line should say `← SIĞMAZ`.
2. Leave the text box (**not** with Enter; click an empty spot), then press **[U]**.
3. This time the name is converted with `new FixedString32Bytes(name)`, without cutting:
   - Panel: `KIR: ArgumentException, kart GÖNDERİLMEDİ (Console'a bak)` (card NOT sent, check the Console)
   - Red error in the Console: `ArgumentException: FixedString32Bytes: Truncation while copying "ğğğ..."`
   - The name doesn't change in any window.
4. Type a short name and press **[U]** again: it fits, so it's sent normally.

Lesson: a FixedString has limited room. When you put user text into it, use **CopyFromTruncated** or check the length first. If we hadn't caught this error, the rest of the code in that frame wouldn't have run either.

## Code tour
**`PlayerCard.cs`**: our own type.
- `NetworkSerialize`: `Name` first, then `ColorIndex`. NGO calls the same method for writing and reading.
- `Equals` / `GetHashCode`: for the NetworkVariable's "did it change?" check.

**`NamePlayer.cs`**: the player.
- `Card`: `NetworkVariable<PlayerCard>`. Only the server writes.
- `OnNetworkSpawn`: the server writes the default card (`Oyuncu N`). Everyone subscribes to `OnValueChanged` and applies the current card right away.
- `SendCard`: builds the card with `CopyFromTruncated`, sends it with `SetCardRpc`.
- `SendCardBroken`: the [U] break key, `new FixedString32Bytes(...)`.
- `SetCardRpc` (runs on the server): fixes an empty name and the color number, writes `Card.Value` if the card is different.
- `OnCardChanged`: the cube's color and the GameObject's name.
- `DrawPanel`: the owner's panel. Buttons at the top, in a fixed place.

## Pitfalls
- Using `string` in a NetworkVariable: `string` has no fixed size; use a FixedString for NetworkVariables. (`string` works as an RPC parameter, but a lasting value like a name belongs in a NetworkVariable.)
- **Counting letters instead of bytes**: a 20-letter Turkish name may not fit in 29 bytes.
- `new FixedString32Bytes(userText)`: throws on long text. Use `CopyFromTruncated`.
- **Forgetting a field** in `NetworkSerialize`: it's never sent; the other side always has the default value (0, empty).
- Writing and reading in a different order (e.g. writing a field only sometimes with an `if`): the other side reads bytes into the wrong field and the data is garbage.
- Getting `IEquatable` wrong: if `Equals` always returns `true`, the NetworkVariable never sends any change.
- Writing the client's card without checking it: empty name, a color number that doesn't exist. The server always checks (2.1).

## Previous / Next
[← 2.3 – Networked Scene Management](../../2_3_Network_Scenes/Docs/README.md) · Next: [2.5 – NetworkList: a scoreboard →](../../2_5_NetworkList_Scoreboard/Docs/README.md) · [All lessons](../../../README.md)
