<p align="center">
  <img src="https://raw.githubusercontent.com/aldirafa/PSXMCL/main/assets/readme/hero.png" width="100%" alt="PSXMCL: a .NET library to read, edit and write PlayStation memory cards and Final Fantasy Tactics saves. A 16-block memory card shows the directory in block 0 and the FFT save in block 1.">
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/PSXMCL"><img src="https://img.shields.io/nuget/v/PSXMCL?color=8B7CFF&label=NuGet" alt="NuGet version"></a>
  <a href="https://github.com/aldirafa/PSXMCL/actions/workflows/ci.yml"><img src="https://github.com/aldirafa/PSXMCL/actions/workflows/ci.yml/badge.svg" alt="CI status"></a>
  <a href="https://github.com/aldirafa/PSXMCL/wiki"><img src="https://img.shields.io/badge/docs-wiki-F2C14E" alt="Wiki"></a>
  <a href="https://ko-fi.com/Y0F020WAJC"><img src="https://img.shields.io/badge/Ko--fi-support-ff5e5b?logo=ko-fi&logoColor=white" alt="Support on Ko-fi"></a>
</p>

PSXMCL opens a PlayStation memory card image, hands you the Final Fantasy Tactics save inside it as typed records, and writes the edited card back. It works from F#, C# and Visual Basic .NET.

```bash
dotnet add package PSXMCL
```

## See it work

Point it at a `.mcd` file and read what is in there:

```fsharp
open PSXMCL

let card = MemoryCard.read "Final Fantasy Tactics_1.mcd"
let fft  = FinalFantasyTactics.load card.Files.[0]

printfn "%s, %s, level %d"
    (FinalFantasyTacticsStrings.getMainCharacterName fft.MainCharName)
    (FinalFantasyTacticsStrings.getJobName fft.MainCharJob)
    fft.MainCharLevel

for unit in fft.Units |> Array.truncate 3 do
    printfn "%s" (FinalFantasyTacticsStrings.formatUnitSummary unit)
```

Output, from the sample card in this repository:

```text
Ramza, Squire, level 99
Ramza (Chapter 2/3) - Squire
Male - Oracle
Male - Chemist
```

<details>
<summary><b>C#</b></summary>

```csharp
using System.Linq;
using PSXMCL;

var card = MemoryCard.Read("Final Fantasy Tactics_1.mcd");
var fft = FinalFantasyTactics.Load(card.Files[0]);

Console.WriteLine($"{FinalFantasyTacticsStrings.GetMainCharacterName(fft.MainCharName)}, " +
                  $"{FinalFantasyTacticsStrings.GetJobName(fft.MainCharJob)}, level {fft.MainCharLevel}");

foreach (var unit in fft.Units.Take(3))
    Console.WriteLine(FinalFantasyTacticsStrings.FormatUnitSummary(unit));
```

</details>

<details>
<summary><b>Visual Basic .NET</b></summary>

```vb
Imports System.Linq
Imports PSXMCL

Dim card = MemoryCard.Read("Final Fantasy Tactics_1.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

Console.WriteLine(FinalFantasyTacticsStrings.GetMainCharacterName(fft.MainCharName) & ", " &
                  FinalFantasyTacticsStrings.GetJobName(fft.MainCharJob) & ", level " & fft.MainCharLevel)

For Each unit In fft.Units.Take(3)
    Console.WriteLine(FinalFantasyTacticsStrings.FormatUnitSummary(unit))
Next
```

</details>

## What is inside

| Module | What it does |
| --- | --- |
| `MemoryCard` | Reads and writes 128 KB card images: directory, title frame, icon frames and each file's data. Tested with `.mcd` files. |
| `FinalFantasyTactics` | Parses an FFT save block into typed records: main character, roster units, inventory, fur shop, options. Unknown bytes survive a round trip. Keeps the game's per-frame parity bits right, with `FindBadParityFrames`, `IsParityValid` and `FixParity` to check or repair a save. |
| `FinalFantasyTacticsEnums` | Typed helpers for palettes, gender flags, equipment slots and ability slots. |
| `FinalFantasyTacticsStrings` | Turns raw values into text: item, job, zodiac, skillset and reaction/support/movement ability names, character identities, play time as `HH:MM:SS`, FFT's own text encoding. |
| `FinalFantasyTacticsMechanics` | Battle mechanics: raw stats to the numbers shown in game (with or without equipment), level up and down, zodiac compatibility, EXP and JP formulas, Brave and Faith rules. |

XML documentation ships with the package, so IntelliSense works out of the box.

## Edit a save

<p align="center">
  <img src="https://raw.githubusercontent.com/aldirafa/PSXMCL/main/assets/readme/workflow.png" width="100%" alt="Edit flow in six steps: MemoryCard.read, FinalFantasyTactics.load, edit fields, FinalFantasyTactics.toSaveFile, MemoryCard.withFileData, MemoryCard.write.">
</p>

Records are immutable and the `With...` helpers never modify their input. Copies are shallow: arrays inside a record (such as `Units` or `PlayerInventory`) are shared and writable, so treat them as read-only and use the helpers to change them. The original card stays as it was until you write a new file.

```fsharp
open PSXMCL

let card = MemoryCard.read "save.mcd"
let fft  = FinalFantasyTactics.load card.Files.[0]

let edited =
    { fft with
        MainCharName = FinalFantasyTacticsStrings.encodeMainCharacterName "John"
        MainCharJob  = 0x05uy }

let saveFile = FinalFantasyTactics.toSaveFile edited card.Files.[0]
card |> MemoryCard.withFileData saveFile |> MemoryCard.write "save_modified.mcd"
```

F# records cannot be copied with `with` from C# or VB, so `FinalFantasyTactics` has `With...` helpers that do the same job:

<details>
<summary><b>C#</b></summary>

```csharp
using PSXMCL;

var card = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(card.Files[0]);

var edited = FinalFantasyTactics.WithMainCharName(FinalFantasyTacticsStrings.EncodeMainCharacterName("John"), fft);
edited = FinalFantasyTactics.WithMainCharJob(0x05, edited);

var saveFile = FinalFantasyTactics.ToSaveFile(edited, card.Files[0]);
MemoryCard.Write("save_modified.mcd", MemoryCard.WithFileData(saveFile, card));
```

</details>

<details>
<summary><b>Visual Basic .NET</b></summary>

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("save.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

Dim edited = FinalFantasyTactics.WithMainCharName(FinalFantasyTacticsStrings.EncodeMainCharacterName("John"), fft)
edited = FinalFantasyTactics.WithMainCharJob(&H5, edited)

Dim saveFile = FinalFantasyTactics.ToSaveFile(edited, card.Files(0))
MemoryCard.Write("save_modified.mcd", MemoryCard.WithFileData(saveFile, card))
```

</details>

Every field of a save and of a unit can be edited from C# and VB:

- **Save:** `WithMainCharName`, `WithMainCharJob`, `WithMainCharLevel`, `WithSaveDate`, `WithGameTime`, `WithWarFunds`, `WithMapPosition`, `WithUnit`, `WithInventoryQuantity`, `WithPlayerInventory`, `WithFurShopQuantity`, `WithFurShopInventory`, `WithPlayerOptions`.
- **Unit:** `WithUnitLevel`, `WithUnitJob`, `WithUnitExperience`, `WithUnitBraveFaith`, `WithUnitStats`, `WithUnitNickname`, `WithUnitJobJp`, `WithUnitCharacterIdentity`, `WithUnitPartyId`, `WithUnitPalette`, `WithUnitGenderFlags`, `WithUnitBirthday`, `WithUnitZodiac`, `WithUnitSecondarySkillset`, `WithUnitReactionAbility`, `WithUnitSupportAbility`, `WithUnitMovementAbility`, `WithUnitNameId`, `WithUnitUnlockedJobs`, `WithUnitJobAbilities`, `WithUnitJobLevels`.
- **Typed, in `FinalFantasyTacticsEnums`:** `SetEquipment`, `SetAbility`, `SetUnitIdentity`, `SetUnitPalette`, `SetUnitGenderFlag`.

## Battle mechanics

A save stores *raw* stats; the game shows numbers derived from them by class multipliers and equipment. `FinalFantasyTacticsMechanics` does that conversion, with the stats of a unit alone or with the bonuses of what it wears:

```fsharp
open PSXMCL

let fft  = FinalFantasyTactics.load (MemoryCard.read "Final Fantasy Tactics_1.mcd").Files.[0]
let ramza = fft.Units.[0]

let alone = FinalFantasyTacticsMechanics.tryGetBaseStats ramza            // no equipment
let worn  = FinalFantasyTacticsMechanics.tryGetStatsWithEquipment ramza   // with equipment

let s = worn.Value
printfn "HP %d  MP %d  Speed %d  PA %d  MA %d  Move %d  Jump %d" s.Hp s.Mp s.Speed s.Pa s.Ma s.Move s.Jump
```

```text
HP 1112  MP 375  Speed 22  PA 34  MA 30  Move 5  Jump 3
```

The same unit without equipment has HP 912, MP 295, Speed 20, PA 32 and MA 25. Both come back as `None` (or `null` in C#) when the unit's job ID is not a class in the guide. The module also covers level up and down projection, the raw-stat ranges of new units, zodiac compatibility, the EXP and JP formulas, and the Brave and Faith rules (starting ranges, permanent change, when a unit leaves the party); see the [wiki page](https://github.com/aldirafa/PSXMCL/wiki/Battle-Mechanics).

> The formulas and the class and equipment tables come from the **FFT Battle Mechanics Guide** by **Aerostar** ([homepage](https://www.m-l.org/~greerga/fftnet/fftmech/)). See [Credits](#credits).

## Good to know

- **FFT text is not ASCII.** Names use the game's own character table. Use `encodeMainCharacterName` and `getMainCharacterName` (letters, digits and spaces) instead of writing bytes yourself.
- **Edited saves stay loadable.** The game rejects a save whose per-frame parity bits are wrong ("Data may be damaged"). `ToSaveFile` keeps them right; `IsParityValid` checks a file that came from elsewhere. See the [wiki](https://github.com/aldirafa/PSXMCL/wiki/FFT-Save-Format).
- **Values are not clamped.** PSXMCL does not enforce level, Brave or Faith limits. Your app decides what is allowed.
- **Bad input fails loudly.** A card of the wrong size, a block outside 1 to 15, or save data of the wrong length throws an `ArgumentException` rather than writing a broken card.
- **Damaged cards still open.** A cyclic or out-of-range block chain stops cleanly instead of throwing.

## Documentation

| | |
| --- | --- |
| [USAGE.md](USAGE.md) | Step-by-step scenarios in F#, C# and VB |
| [Wiki](https://github.com/aldirafa/PSXMCL/wiki) | Getting started, card and save format reference, battle mechanics, cookbook, FAQ, contributing |
| [Source](MemoryCard.fs) | [`MemoryCard.fs`](MemoryCard.fs) · [`FinalFantasyTactics.fs`](FinalFantasyTactics.fs) · [`.Enums.fs`](FinalFantasyTactics.Enums.fs) · [`.Strings.fs`](FinalFantasyTactics.Strings.fs) |

## Credits

PSXMCL stands on community research. Thank you to:

- **Aerostar**, for the [FFT Battle Mechanics Guide](https://www.m-l.org/~greerga/fftnet/fftmech/): the stat, level-up, zodiac, EXP and JP formulas and the class and equipment tables behind `FinalFantasyTacticsMechanics`. Aerostar's GameShark Handbook also gave the character and sprite IDs and the skillset and reaction/support/movement ability names.
- The [FFHacktics wiki](https://ffhacktics.com/wiki/Memory_Card_Format) and its contributors, for the memory-card and save-data layout.

## Support

PSXMCL is a hobby project. If it saved you some time, you can [buy me a coffee on Ko-fi](https://ko-fi.com/Y0F020WAJC).
