# Usage

Step-by-step scenarios for PSXMCL. Every scenario is shown in F#, Visual Basic .NET and C# (some F#-only helpers are noted where they apply).

Install the package first:

```bash
dotnet add package PSXMCL
```

**Contents**

1. [Read an FFT save from a memory card](#1-read-an-fft-save-from-a-memory-card)
2. [Show inventory and fur-shop items](#2-show-inventory-and-fur-shop-items)
3. [Build a unit summary for a roster screen](#3-build-a-unit-summary-for-a-roster-screen)
4. [Edit a save and write it back](#4-edit-a-save-and-write-it-back)
5. [Use enum-oriented edit helpers](#5-use-enum-oriented-edit-helpers)
6. [Use lookup helpers directly](#6-use-lookup-helpers-directly)
7. [Edit a single unit](#7-edit-a-single-unit)
8. [Change identity, palette and flags](#8-change-identity-palette-and-flags)
9. [Show the stats the game would display](#9-show-the-stats-the-game-would-display)

> **Using C# or VB?** F# records cannot be copied with `with` from those languages. Use the `With...` helpers on `FinalFantasyTactics`; each returns an updated copy and never modifies the original. Copies are shallow: arrays inside a record (such as `Units`) are shared with the original, so do not assign into them (`fft.Units[0] = ...`); use the helpers instead. A tuple property such as `SaveDate` is read as `Item1` / `Item2`.

Short recipes live in the [wiki cookbook](https://github.com/aldirafa/PSXMCL/wiki/Cookbook).

## 1. Read an FFT save from a memory card

### F#

```fsharp
open PSXMCL

let memoryCard = MemoryCard.read "Final Fantasy Tactics_1.mcd"
let fft = FinalFantasyTactics.load memoryCard.Files.[0]

printfn "Main character: %s" (FinalFantasyTacticsStrings.getMainCharacterName fft.MainCharName)
printfn "Job: %s" (FinalFantasyTacticsStrings.getJobName fft.MainCharJob)
printfn "Save date: %s" (FinalFantasyTacticsStrings.getSaveDateText fft.SaveDate)
```

### Visual Basic .NET

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("Final Fantasy Tactics_1.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

Console.WriteLine("Main character: " & FinalFantasyTacticsStrings.GetMainCharacterName(fft.MainCharName))
Console.WriteLine("Job: " & FinalFantasyTacticsStrings.GetJobName(fft.MainCharJob))
Console.WriteLine("Save date: " & FinalFantasyTacticsStrings.GetSaveDateText(fft.SaveDate.Item1, fft.SaveDate.Item2))
```

### C#

```csharp
using PSXMCL;

var memoryCard = MemoryCard.Read("Final Fantasy Tactics_1.mcd");
var fft = FinalFantasyTactics.Load(memoryCard.Files[0]);

Console.WriteLine("Main character: " + FinalFantasyTacticsStrings.GetMainCharacterName(fft.MainCharName));
Console.WriteLine("Job: " + FinalFantasyTacticsStrings.GetJobName(fft.MainCharJob));
Console.WriteLine("Save date: " + FinalFantasyTacticsStrings.GetSaveDateText(fft.SaveDate.Item1, fft.SaveDate.Item2));
```

## 2. Show inventory and fur-shop items

The inventory and fur-shop arrays are byte-indexed tables. Each byte position is the item ID and each value is the quantity.

### F#

```fsharp
open PSXMCL

let memoryCard = MemoryCard.read "save.mcd"
let fft = FinalFantasyTactics.load memoryCard.Files.[0]

let itemSlot = 0x01uy
let quantity = fft.PlayerInventory.[int itemSlot]
let display = FinalFantasyTacticsStrings.formatInventoryItem itemSlot quantity
printfn "%s" display

let furSlot = 0x2Auy
let furQuantity = fft.FurShopInventory.[int furSlot]
let furDisplay = FinalFantasyTacticsStrings.formatFurShopItem furSlot furQuantity
printfn "%s" furDisplay
```

### Visual Basic .NET

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("save.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

Dim itemSlot As Byte = &H1
Dim quantity As Byte = fft.PlayerInventory(itemSlot)
Dim display As String = FinalFantasyTacticsStrings.FormatInventoryItem(itemSlot, quantity)
Console.WriteLine(display)

Dim furSlot As Byte = &H2A
Dim furQuantity As Byte = fft.FurShopInventory(furSlot)
Dim furDisplay As String = FinalFantasyTacticsStrings.FormatFurShopItem(furSlot, furQuantity)
Console.WriteLine(furDisplay)
```

### C#

```csharp
using PSXMCL;

var memoryCard = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(memoryCard.Files[0]);

byte itemSlot = 0x01;
byte quantity = fft.PlayerInventory[itemSlot];
string display = FinalFantasyTacticsStrings.FormatInventoryItem(itemSlot, quantity);
Console.WriteLine(display);

byte furSlot = 0x2A;
byte furQuantity = fft.FurShopInventory[furSlot];
string furDisplay = FinalFantasyTacticsStrings.FormatFurShopItem(furSlot, furQuantity);
Console.WriteLine(furDisplay);
```

## 3. Build a unit summary for a roster screen

### F#

```fsharp
open PSXMCL

let memoryCard = MemoryCard.read "save.mcd"
let fft = FinalFantasyTactics.load memoryCard.Files.[0]

for unit in fft.Units do
    let summary = FinalFantasyTacticsStrings.formatUnitSummary unit
    printfn "%s" summary
```

### Visual Basic .NET

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("save.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

For Each unit In fft.Units
    Dim summary As String = FinalFantasyTacticsStrings.FormatUnitSummary(unit)
    Console.WriteLine(summary)
Next
```

### C#

```csharp
using PSXMCL;

var memoryCard = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(memoryCard.Files[0]);

foreach (var unit in fft.Units)
{
    string summary = FinalFantasyTacticsStrings.FormatUnitSummary(unit);
    Console.WriteLine(summary);
}
```

## 4. Edit a save and write it back

### F#

```fsharp
open PSXMCL

let memoryCard = MemoryCard.read "save.mcd"
let fft = FinalFantasyTactics.load memoryCard.Files.[0]

let editedFft =
    { fft with
        MainCharName = FinalFantasyTacticsStrings.encodeMainCharacterName "Ramza"
        MainCharLevel = 99uy
        MainCharJob = 0x35uy }

let updatedSaveFile = FinalFantasyTactics.toSaveFile editedFft memoryCard.Files.[0]
let updatedMemoryCard = MemoryCard.withFileData updatedSaveFile memoryCard
MemoryCard.write "save_modified.mcd" updatedMemoryCard
```

### Visual Basic .NET

VB.NET and C# cannot use `with` on F# records, so use the `With...` helpers; each returns an updated copy. Copies are shallow, so do not assign into arrays such as `fft.Units` (see the note at the top).

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("save.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

Dim editedFft = FinalFantasyTactics.WithMainCharName(FinalFantasyTacticsStrings.EncodeMainCharacterName("Ramza"), fft)
editedFft = FinalFantasyTactics.WithMainCharLevel(99, editedFft)
editedFft = FinalFantasyTactics.WithMainCharJob(&H35, editedFft)

Dim updatedSaveFile = FinalFantasyTactics.ToSaveFile(editedFft, card.Files(0))
Dim updatedMemoryCard = MemoryCard.WithFileData(updatedSaveFile, card)
MemoryCard.Write("save_modified.mcd", updatedMemoryCard)
```

### C#

```csharp
using PSXMCL;

var memoryCard = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(memoryCard.Files[0]);

var editedFft = FinalFantasyTactics.WithMainCharName(FinalFantasyTacticsStrings.EncodeMainCharacterName("Ramza"), fft);
editedFft = FinalFantasyTactics.WithMainCharLevel(99, editedFft);
editedFft = FinalFantasyTactics.WithMainCharJob(0x35, editedFft);

var updatedSaveFile = FinalFantasyTactics.ToSaveFile(editedFft, memoryCard.Files[0]);
var updatedMemoryCard = MemoryCard.WithFileData(updatedSaveFile, memoryCard);
MemoryCard.Write("save_modified.mcd", updatedMemoryCard);
```

## 5. Use enum-oriented edit helpers

### F#

```fsharp
open PSXMCL

let memoryCard = MemoryCard.read "save.mcd"
let fft = FinalFantasyTactics.load memoryCard.Files.[0]

let editedUnit =
    fft.Units.[0]
    |> FinalFantasyTacticsEnums.setEquipment FinalFantasyTacticsEnums.EquipmentSlot.Head 0x90uy
    |> FinalFantasyTacticsEnums.setAbility FinalFantasyTacticsEnums.AbilitySlot.Reaction 0x003Aus

let editedFft = FinalFantasyTactics.withUnit 0 editedUnit fft
```

### C#

```csharp
using PSXMCL;

var memoryCard = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(memoryCard.Files[0]);

var editedUnit = FinalFantasyTacticsEnums.SetEquipment(FinalFantasyTacticsEnums.EquipmentSlot.Head, 0x90, fft.Units[0]);
editedUnit = FinalFantasyTacticsEnums.SetAbility(FinalFantasyTacticsEnums.AbilitySlot.Reaction, 0x003A, editedUnit);

var editedFft = FinalFantasyTactics.WithUnit(0, editedUnit, fft);
```

## 6. Use lookup helpers directly

### F#

```fsharp
open PSXMCL

let itemName = FinalFantasyTacticsStrings.getItemName 0x01uy
let jobName = FinalFantasyTacticsStrings.getJobName 0x35uy
let zodiacName = FinalFantasyTacticsStrings.getZodiacName FinalFantasyTactics.ZodiacSign.Scorpio

printfn "%s / %s / %s" itemName jobName zodiacName

// Skillsets, reaction/support/movement abilities and play time
let skillsetName = FinalFantasyTacticsStrings.getSkillsetName 0x05uy   // Basic Skill
let abilityName = FinalFantasyTacticsStrings.getAbilityName 0x1B8us    // Reflect
let playTime = FinalFantasyTacticsStrings.getGameTimeClockText 212740u // 59:05:40

printfn "%s / %s / %s" skillsetName abilityName playTime
```

### Visual Basic .NET

```vb
Imports PSXMCL

Dim itemName As String = FinalFantasyTacticsStrings.GetItemName(&H1)
Dim jobName As String = FinalFantasyTacticsStrings.GetJobName(&H35)
Dim zodiacName As String = FinalFantasyTacticsStrings.GetZodiacName(FinalFantasyTactics.ZodiacSign.Scorpio)

Console.WriteLine($"{itemName} / {jobName} / {zodiacName}")

' Skillsets, reaction/support/movement abilities and play time
Dim skillsetName As String = FinalFantasyTacticsStrings.GetSkillsetName(&H5)    ' Basic Skill
Dim abilityName As String = FinalFantasyTacticsStrings.GetAbilityName(&H1B8)    ' Reflect
Dim playTime As String = FinalFantasyTacticsStrings.GetGameTimeClockText(212740) ' 59:05:40

Console.WriteLine($"{skillsetName} / {abilityName} / {playTime}")
```

### C#

```csharp
using PSXMCL;

string itemName = FinalFantasyTacticsStrings.GetItemName(0x01);
string jobName = FinalFantasyTacticsStrings.GetJobName(0x35);
string zodiacName = FinalFantasyTacticsStrings.GetZodiacName(FinalFantasyTactics.ZodiacSign.Scorpio);

Console.WriteLine($"{itemName} / {jobName} / {zodiacName}");

// Skillsets, reaction/support/movement abilities and play time
string skillsetName = FinalFantasyTacticsStrings.GetSkillsetName(0x05);     // Basic Skill
string abilityName = FinalFantasyTacticsStrings.GetAbilityName(0x1B8);      // Reflect
string playTime = FinalFantasyTacticsStrings.GetGameTimeClockText(212740);  // 59:05:40

Console.WriteLine($"{skillsetName} / {abilityName} / {playTime}");
```

Skillset and ability names come from Aerostar's GameShark Handbook ([homepage](https://www.m-l.org/~greerga/fftnet/fftmech/)). Only reaction, support and movement abilities (IDs 0x1A6 to 0x1FD) are named; a few skillset IDs such as 0x4D are missing from the source and come back as `Unknown skillset 0x4D`.

## 7. Edit a single unit

`WithUnit*` helpers return an edited copy of a `UnitStats`; put it back with `WithUnit`.
Available: `WithUnitLevel`, `WithUnitJob`, `WithUnitExperience`, `WithUnitBraveFaith`,
`WithUnitStats` (raw HP/MP/SP/PA/MA, 24-bit), `WithUnitNickname`, `WithUnitJobJp`, plus the ones in
[section 8](#8-change-identity-palette-and-flags) and `WithUnitUnlockedJobs`, `WithUnitJobAbilities`,
`WithUnitJobLevels`, `WithUnitNameId`.

### F#

```fsharp
open PSXMCL

let memoryCard = MemoryCard.read "save.mcd"
let fft = FinalFantasyTactics.load memoryCard.Files.[0]

let editedUnit =
    fft.Units.[0]
    |> FinalFantasyTactics.withUnitLevel 99uy
    |> FinalFantasyTactics.withUnitBraveFaith 70uy 70uy
    |> FinalFantasyTactics.withUnitNickname (FinalFantasyTacticsStrings.encodeUnitNickname "Boss")

let editedFft = FinalFantasyTactics.withUnit 0 editedUnit fft
```

### Visual Basic .NET

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("save.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

Dim editedUnit = FinalFantasyTactics.WithUnitLevel(99, fft.Units(0))
editedUnit = FinalFantasyTactics.WithUnitBraveFaith(70, 70, editedUnit)
editedUnit = FinalFantasyTactics.WithUnitNickname(FinalFantasyTacticsStrings.EncodeUnitNickname("Boss"), editedUnit)

Dim editedFft = FinalFantasyTactics.WithUnit(0, editedUnit, fft)
```

### C#

```csharp
using PSXMCL;

var memoryCard = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(memoryCard.Files[0]);

var editedUnit = FinalFantasyTactics.WithUnitLevel(99, fft.Units[0]);
editedUnit = FinalFantasyTactics.WithUnitBraveFaith(70, 70, editedUnit);
editedUnit = FinalFantasyTactics.WithUnitNickname(FinalFantasyTacticsStrings.EncodeUnitNickname("Boss"), editedUnit);

var editedFft = FinalFantasyTactics.WithUnit(0, editedUnit, fft);
```

## 8. Change identity, palette and flags

Typed helpers in `FinalFantasyTacticsEnums` cover identity, palette and the gender/flag bits; each flag helper changes one bit and keeps the others. Raw versions (`WithUnitCharacterIdentity`, `WithUnitPalette`, `WithUnitGenderFlags`, `WithUnitPartyId`, `WithUnitBirthday`, `WithUnitZodiac`, `WithUnitSecondarySkillset`, `WithUnitReactionAbility`, `WithUnitSupportAbility`, `WithUnitMovementAbility`) live on `FinalFantasyTactics`.

### F#

```fsharp
open PSXMCL

let memoryCard = MemoryCard.read "save.mcd"
let fft = FinalFantasyTactics.load memoryCard.Files.[0]

let editedUnit =
    fft.Units.[1]
    |> FinalFantasyTacticsEnums.setUnitIdentity FinalFantasyTacticsEnums.CharacterIdentity.GenericFemale
    |> FinalFantasyTacticsEnums.setUnitPalette FinalFantasyTacticsEnums.Palette.Shadows
    |> FinalFantasyTacticsEnums.setUnitGenderFlag FinalFantasyTacticsEnums.GenderFlags.Male false
    |> FinalFantasyTacticsEnums.setUnitGenderFlag FinalFantasyTacticsEnums.GenderFlags.Female true

let editedFft = FinalFantasyTactics.withUnit 1 editedUnit fft
```

### Visual Basic .NET

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("save.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))

Dim editedUnit = FinalFantasyTacticsEnums.SetUnitIdentity(FinalFantasyTacticsEnums.CharacterIdentity.GenericFemale, fft.Units(1))
editedUnit = FinalFantasyTacticsEnums.SetUnitPalette(FinalFantasyTacticsEnums.Palette.Shadows, editedUnit)
editedUnit = FinalFantasyTacticsEnums.SetUnitGenderFlag(FinalFantasyTacticsEnums.GenderFlags.Male, False, editedUnit)
editedUnit = FinalFantasyTacticsEnums.SetUnitGenderFlag(FinalFantasyTacticsEnums.GenderFlags.Female, True, editedUnit)

Dim editedFft = FinalFantasyTactics.WithUnit(1, editedUnit, fft)
```

### C#

```csharp
using PSXMCL;

var memoryCard = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(memoryCard.Files[0]);

var editedUnit = FinalFantasyTacticsEnums.SetUnitIdentity(FinalFantasyTacticsEnums.CharacterIdentity.GenericFemale, fft.Units[1]);
editedUnit = FinalFantasyTacticsEnums.SetUnitPalette(FinalFantasyTacticsEnums.Palette.Shadows, editedUnit);
editedUnit = FinalFantasyTacticsEnums.SetUnitGenderFlag(FinalFantasyTacticsEnums.GenderFlags.Male, false, editedUnit);
editedUnit = FinalFantasyTacticsEnums.SetUnitGenderFlag(FinalFantasyTacticsEnums.GenderFlags.Female, true, editedUnit);

var editedFft = FinalFantasyTactics.WithUnit(1, editedUnit, fft);
```

## 9. Show the stats the game would display

A save stores raw stats. `FinalFantasyTacticsMechanics` turns them into the numbers the game shows, using the unit's class and (optionally) its equipment. Formulas and tables come from the FFT Battle Mechanics Guide by Aerostar ([homepage](https://www.m-l.org/~greerga/fftnet/fftmech/)).

The results are options: `None` in F#, `null` in C# and `Nothing` in VB when the unit's job ID is not a class in the guide.

### F#

```fsharp
open PSXMCL

let memoryCard = MemoryCard.read "save.mcd"
let fft = FinalFantasyTactics.load memoryCard.Files.[0]
let unit = fft.Units.[0]

match FinalFantasyTacticsMechanics.tryGetStatsWithEquipment unit with
| Some s -> printfn "HP %d  MP %d  Speed %d  PA %d  MA %d  Move %d  Jump %d" s.Hp s.Mp s.Speed s.Pa s.Ma s.Move s.Jump
| None -> printfn "Unknown class"

// The same unit if it were level 50 (raw stats recalculated within its current class)
let atFifty = FinalFantasyTacticsMechanics.tryProjectUnitToLevel 50uy unit
```

### Visual Basic .NET

```vb
Imports PSXMCL

Dim card = MemoryCard.Read("save.mcd")
Dim fft = FinalFantasyTactics.Load(card.Files(0))
Dim unit = fft.Units(0)

Dim stats = FinalFantasyTacticsMechanics.TryGetStatsWithEquipment(unit)
If stats IsNot Nothing Then
    Dim s = stats.Value
    Console.WriteLine($"HP {s.Hp}  MP {s.Mp}  Speed {s.Speed}  PA {s.Pa}  MA {s.Ma}  Move {s.Move}  Jump {s.Jump}")
End If

' The same unit if it were level 50 (raw stats recalculated within its current class)
Dim atFifty = FinalFantasyTacticsMechanics.TryProjectUnitToLevel(50, unit)
```

### C#

```csharp
using PSXMCL;

var memoryCard = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(memoryCard.Files[0]);
var unit = fft.Units[0];

var stats = FinalFantasyTacticsMechanics.TryGetStatsWithEquipment(unit);
if (stats != null)
{
    var s = stats.Value;
    Console.WriteLine($"HP {s.Hp}  MP {s.Mp}  Speed {s.Speed}  PA {s.Pa}  MA {s.Ma}  Move {s.Move}  Jump {s.Jump}");
}

// The same unit if it were level 50 (raw stats recalculated within its current class)
var atFifty = FinalFantasyTacticsMechanics.TryProjectUnitToLevel(50, unit);
```

Use `TryGetBaseStats` for the stats without equipment.

The same module also has the guide's Brave and Faith rules: `GetInitialBraveFaithRange`, `CalculatePermanentGain`, `IsChicken`, `GetBraveStanding` and `GetFaithStanding` (whether a unit would leave the party). They only compute; nothing is enforced. More in the [wiki](https://github.com/aldirafa/PSXMCL/wiki/Battle-Mechanics).

## Notes

- `FinalFantasyTactics` works with parsed save data, not raw memory-card sectors.
- `FinalFantasyTacticsStrings` is intentionally presentation-only and does not mutate data.
- Values are not range-checked: level, Brave and Faith limits are left to the application that uses the library.
- The game refuses a save whose per-frame parity bits are wrong. `ToSaveFile` keeps them right; use `FindBadParityFrames`, `IsParityValid` or `FixParity` on a file that came from another tool. See the [wiki](https://github.com/aldirafa/PSXMCL/wiki/FFT-Save-Format).
- Input that cannot be written safely (wrong card size, block index outside 1 to 15, wrong save-data length, a unit index outside the roster) throws an `ArgumentException` or `ArgumentOutOfRangeException`.
- FFT stores text in its own character table. Always go through `encodeMainCharacterName`, `encodeUnitNickname` and the matching `get...` functions.
- Need another display helper, such as for abilities or equipment slots? It can be added next to the current lookup functions. Open an issue or a pull request.
