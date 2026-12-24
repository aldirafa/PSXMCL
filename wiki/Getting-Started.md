# Getting Started

## Requirements

- .NET 10 (the package targets `net10.0`).
- A memory card image of exactly 131 072 bytes (128 KB). PSXMCL was tested with `.mcd` files.

## Install

```bash
dotnet add package PSXMCL
```

F# projects also need `FSharp.Core`, which the SDK adds for you. C# and VB projects pick it up as a dependency of the package.

## Read a save

```fsharp
open PSXMCL

let card = MemoryCard.read "Final Fantasy Tactics_1.mcd"
let fft  = FinalFantasyTactics.load card.Files.[0]

printfn "%s" (FinalFantasyTacticsStrings.getMainCharacterName fft.MainCharName)
```

<details>
<summary><b>C#</b></summary>

```csharp
using PSXMCL;

var card = MemoryCard.Read("Final Fantasy Tactics_1.mcd");
var fft = FinalFantasyTactics.Load(card.Files[0]);

Console.WriteLine(FinalFantasyTacticsStrings.GetMainCharacterName(fft.MainCharName));
```

</details>

<details>
<summary><b>Visual Basic .NET</b></summary>

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("Final Fantasy Tactics_1.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

Console.WriteLine(FinalFantasyTacticsStrings.GetMainCharacterName(fft.MainCharName))
```

</details>

`card.Files` lists every save on the card, so `Files.[0]` is the first one. If the card holds several games, check each file's `TitleFrame` or `DirectoryEntry.FileName` first (see the [Cookbook](Cookbook#list-the-files-on-a-card)).

## Edit and write back

Records are immutable and the `With...` helpers never modify their input. Copies are shallow: arrays inside a record (such as `Units` or `PlayerInventory`) are shared and writable, so treat them as read-only and use the helpers to change them.

```fsharp
let edited = fft |> FinalFantasyTactics.withMainCharLevel 99uy

let saveFile = FinalFantasyTactics.toSaveFile edited card.Files.[0]
card |> MemoryCard.withFileData saveFile |> MemoryCard.write "save_modified.mcd"
```

<details>
<summary><b>C#</b></summary>

```csharp
var edited = FinalFantasyTactics.WithMainCharLevel(99, fft);

var saveFile = FinalFantasyTactics.ToSaveFile(edited, card.Files[0]);
MemoryCard.Write("save_modified.mcd", MemoryCard.WithFileData(saveFile, card));
```

</details>

<details>
<summary><b>Visual Basic .NET</b></summary>

```vb
Dim edited = FinalFantasyTactics.WithMainCharLevel(99, fft)

Dim saveFile = FinalFantasyTactics.ToSaveFile(edited, card.Files(0))
MemoryCard.Write("save_modified.mcd", MemoryCard.WithFileData(saveFile, card))
```

</details>

The six steps are always the same: `read`, `load`, edit, `toSaveFile`, `withFileData`, `write`. See the diagram in the [README](https://github.com/aldirafa/PSXMCL#edit-a-save).

## Naming from C# and VB

F# function names are lower camel case. From C# and VB they appear in PascalCase: `MemoryCard.read` becomes `MemoryCard.Read`, `FinalFantasyTactics.withUnitLevel` becomes `FinalFantasyTactics.WithUnitLevel`.

Two things differ from F#:

- F# records cannot be copied with `with`, so use the `With...` helpers.
- A tuple property is read as `Item1` and `Item2`, for example `fft.SaveDate.Item1`.

In VB, names are case-insensitive. A variable called `memoryCard` collides with the `MemoryCard` module, so name it `card`.

## Build from source

```bash
git clone https://github.com/aldirafa/PSXMCL.git
cd PSXMCL
dotnet build PSXMCL.fsproj
dotnet test tests/PSXMCL.Tests
```

Next: the [Cookbook](Cookbook) for common edits.
