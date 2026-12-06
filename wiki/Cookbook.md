# Cookbook

Short recipes for common edits. Each one shows F# and C#. Visual Basic .NET uses the same calls as C#, with VB syntax; see [USAGE.md](https://github.com/aldirafa/PSXMCL/blob/main/USAGE.md) for complete VB programs.

Every recipe assumes this setup:

```fsharp
open PSXMCL

let card = MemoryCard.read "save.mcd"
let fft  = FinalFantasyTactics.load card.Files.[0]

// Write an edited save to a new file (used at the end of the recipes below)
let saveAs path (edited: FinalFantasyTactics.FftSaveData) =
    let saveFile = FinalFantasyTactics.toSaveFile edited card.Files.[0]
    card |> MemoryCard.withFileData saveFile |> MemoryCard.write path
```

```csharp
using PSXMCL;

var card = MemoryCard.Read("save.mcd");
var fft = FinalFantasyTactics.Load(card.Files[0]);

// Write an edited save to a new file (used at the end of the recipes below)
void SaveAs(string path, FinalFantasyTactics.FftSaveData edited)
{
    var saveFile = FinalFantasyTactics.ToSaveFile(edited, card.Files[0]);
    MemoryCard.Write(path, MemoryCard.WithFileData(saveFile, card));
}
```

**Recipes**

- [List the files on a card](#list-the-files-on-a-card)
- [Give one unit a new nickname and level](#give-one-unit-a-new-nickname-and-level)
- [Find a unit by name and edit it](#find-a-unit-by-name-and-edit-it)
- [Set JP for a job](#set-jp-for-a-job)
- [Change a unit's equipment and abilities](#change-a-units-equipment-and-abilities)
- [Set raw stats](#set-raw-stats)
- [Stock an item in the inventory](#stock-an-item-in-the-inventory)
- [Work with bytes instead of files](#work-with-bytes-instead-of-files)
- [Check that nothing changed on a round trip](#check-that-nothing-changed-on-a-round-trip)

## List the files on a card

```fsharp
for f in card.Files do
    let title = f.TitleFrame |> Option.map (fun t -> t.Title) |> Option.defaultValue "(no title)"
    printfn "%s | %s | blocks %A | %d bytes" f.DirectoryEntry.FileName title f.BlockIndices f.Data.Length
```

```csharp
foreach (var f in card.Files)
{
    var title = f.TitleFrame != null ? f.TitleFrame.Value.Title : "(no title)";
    Console.WriteLine($"{f.DirectoryEntry.FileName} | {title} | blocks {string.Join(",", f.BlockIndices)} | {f.Data.Length} bytes");
}
```

`TitleFrame` is an `option` in F#. In C# a missing title is `null`.

## Give one unit a new nickname and level

```fsharp
let unit =
    fft.Units.[1]
    |> FinalFantasyTactics.withUnitLevel 50uy
    |> FinalFantasyTactics.withUnitNickname (FinalFantasyTacticsStrings.encodeUnitNickname "Boss")

fft |> FinalFantasyTactics.withUnit 1 unit |> saveAs "save_modified.mcd"
```

```csharp
var unit = FinalFantasyTactics.WithUnitLevel(50, fft.Units[1]);
unit = FinalFantasyTactics.WithUnitNickname(FinalFantasyTacticsStrings.EncodeUnitNickname("Boss"), unit);

SaveAs("save_modified.mcd", FinalFantasyTactics.WithUnit(1, unit, fft));
```

`withUnit` takes the roster index (0 to 19) and throws `ArgumentOutOfRangeException` for anything else. Nicknames hold up to 15 characters.

## Find a unit by name and edit it

```fsharp
let index =
    fft.Units
    |> Array.findIndex (fun u ->
        FinalFantasyTacticsStrings.getCharacterIdentityName u.CharacterIdentity = "Ramza (Chapter 2/3)")

let ramza = fft.Units.[index] |> FinalFantasyTactics.withUnitBraveFaith 70uy 70uy
fft |> FinalFantasyTactics.withUnit index ramza |> saveAs "save_modified.mcd"
```

```csharp
var index = Array.FindIndex(fft.Units, u =>
    FinalFantasyTacticsStrings.GetCharacterIdentityName(u.CharacterIdentity) == "Ramza (Chapter 2/3)");

var ramza = FinalFantasyTactics.WithUnitBraveFaith(70, 70, fft.Units[index]);
SaveAs("save_modified.mcd", FinalFantasyTactics.WithUnit(index, ramza, fft));
```

Generic recruits all share `0x80` (male) or `0x81` (female), so match them on `JobId`, `Nickname` or position instead. `Array.findIndex` and `FindIndex` throw if nothing matches; use `Array.tryFindIndex` in F# if the unit might be missing.

## Set JP for a job

```fsharp
// jobIndex 0 to 19 (Base to Mime), current JP, total JP
let unit = fft.Units.[0] |> FinalFantasyTactics.withUnitJobJp 3 2000us 2000us
fft |> FinalFantasyTactics.withUnit 0 unit |> saveAs "save_modified.mcd"
```

```csharp
var unit = FinalFantasyTactics.WithUnitJobJp(3, 2000, 2000, fft.Units[0]);
SaveAs("save_modified.mcd", FinalFantasyTactics.WithUnit(0, unit, fft));
```

JP is a `uint16`. The job index is the position in the 20-job table, not the job ID.

## Change a unit's equipment and abilities

```fsharp
let unit =
    fft.Units.[0]
    |> FinalFantasyTacticsEnums.setEquipment FinalFantasyTacticsEnums.EquipmentSlot.Head 0x90uy
    |> FinalFantasyTacticsEnums.setAbility FinalFantasyTacticsEnums.AbilitySlot.Reaction 0x003Aus

fft |> FinalFantasyTactics.withUnit 0 unit |> saveAs "save_modified.mcd"
```

```csharp
var unit = FinalFantasyTacticsEnums.SetEquipment(FinalFantasyTacticsEnums.EquipmentSlot.Head, 0x90, fft.Units[0]);
unit = FinalFantasyTacticsEnums.SetAbility(FinalFantasyTacticsEnums.AbilitySlot.Reaction, 0x003A, unit);

SaveAs("save_modified.mcd", FinalFantasyTactics.WithUnit(0, unit, fft));
```

Item names for any ID come from `FinalFantasyTacticsStrings.getItemName`. `isKnownAbilityRange` checks that an ability ID is within the documented `0x0000` to `0x01FF`.

## Set raw stats

```fsharp
// hp, mp, sp, pa, ma, each up to 0xFFFFFF
let unit = fft.Units.[0] |> FinalFantasyTactics.withUnitStats 4000u 400u 100u 800u 800u
fft |> FinalFantasyTactics.withUnit 0 unit |> saveAs "save_modified.mcd"
```

```csharp
var unit = FinalFantasyTactics.WithUnitStats(4000, 400, 100, 800, 800, fft.Units[0]);
SaveAs("save_modified.mcd", FinalFantasyTactics.WithUnit(0, unit, fft));
```

These are the stored values, not the stats shown in game. A value above `0xFFFFFF` throws `ArgumentOutOfRangeException`.

## Stock an item in the inventory

```fsharp
// item ID 0x01, quantity 99
fft |> FinalFantasyTactics.withInventoryQuantity 0x01uy 99uy |> saveAs "save_modified.mcd"
```

```csharp
SaveAs("save_modified.mcd", FinalFantasyTactics.WithInventoryQuantity(0x01, 99, fft));
```

The inventory is 256 bytes with one byte per item ID, so the quantity is capped by the byte (255). The game's own cap is 99.

## Work with bytes instead of files

For uploads, streams or tests, skip the file system:

```fsharp
let bytes : byte[] = System.IO.File.ReadAllBytes "save.mcd"
let card2 = MemoryCard.readFromBytes bytes
let out   : byte[] = MemoryCard.writeToBytes card2
```

```csharp
byte[] bytes = File.ReadAllBytes("save.mcd");
var card2 = MemoryCard.ReadFromBytes(bytes);
byte[] output = MemoryCard.WriteToBytes(card2);
```

`readFromBytes` throws `ArgumentException` unless the input is exactly 131 072 bytes. `writeToBytes` returns a copy.

## Check that nothing changed on a round trip

```fsharp
let saveFile = FinalFantasyTactics.toSaveFile fft card.Files.[0]
let same = (MemoryCard.withFileData saveFile card |> MemoryCard.writeToBytes) = card.RawData
printfn "identical: %b" same
```

```csharp
var saveFile = FinalFantasyTactics.ToSaveFile(fft, card.Files[0]);
var same = MemoryCard.WriteToBytes(MemoryCard.WithFileData(saveFile, card)).SequenceEqual(card.RawData);
Console.WriteLine($"identical: {same}");
```

Loading and saving without edits should reproduce the card byte for byte. If it does not, please [open an issue](https://github.com/aldirafa/PSXMCL/issues).

---

> Tip: keep the original card. Always write to a new path, test the result in an emulator, and only then replace your real save.
