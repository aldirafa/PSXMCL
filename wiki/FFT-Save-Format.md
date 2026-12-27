# FFT Save Format

Byte layout of the Final Fantasy Tactics save that `FinalFantasyTactics.load` parses. Implemented in [`FinalFantasyTactics.fs`](https://github.com/aldirafa/PSXMCL/blob/main/FinalFantasyTactics.fs).

The layout follows the community documentation on the [FFHacktics wiki](https://ffhacktics.com/wiki/Memory_Card_Format). That page counts offsets from the start of the whole memory-card block. PSXMCL counts from the start of `SaveFile.Data`, which comes after the title and icon frames, so every offset here is the wiki offset minus `0x100`.

`SaveFile.Data` is 7 936 bytes. `load` needs at least 7 048 bytes (`0x1B84` + 4) and throws `ArgumentException` for anything shorter.

## Save-level fields

| Offset | Size | `FftSaveData` field | Notes |
| --- | --- | --- | --- |
| 0x0001 | 17 | `MainCharName` | FFT text, see below |
| 0x0012 | 1 | `MainCharJob` | Job ID |
| 0x0013 | 1 | `MainCharLevel` | |
| 0x0014 | 2 | `SaveDate` | Month, day |
| 0x0016 | 1 | `MapPosition` | |
| 0x0018 | 8 | (written by `toSaveFile`) | Parity bits, see below |
| 0x0020 | 4 | `GameTime` | Little endian. Play time in seconds: 212740 is 59:05:40. `getGameTimeClockText` formats it as `HH:MM:SS` |
| 0x0384 | 20 × 224 | `Units` | Roster, 0xE0 bytes each |
| 0x1504 | 256 | `PlayerInventory` | One byte per item ID, value is the quantity |
| 0x1604 | 256 | `FurShopInventory` | Same layout |
| 0x1834 | 4 | `WarFunds` | Little endian, in gil, at most 99 999 999 |
| 0x183C | 4 | `SaveDate` | Month, the copy the game loads |
| 0x1840 | 4 | `SaveDate` | Day, the copy the game loads |
| 0x1848 | 4 | `MapPosition` | World map location, the copy the game loads |
| 0x1B84 | 4 | `PlayerOptions` | |

`WarFunds` matches the amount shown in the game for the sample saves (2 995 499 and 1 283 940) and an edited amount loads in the game. The month, day and location are stored twice. The game's load routine reads only the copies after `WarFunds`; the ones in the header are for the list of saves. When one of them is edited, `toSaveFile` writes both.

### Parity bits

The 8 bytes at 0x0018 hold one bit for each of the 64 frames (128 bytes each) in the memory-card block, title and icon included. The first frame is the highest bit of the first byte. A bit is 1 when the frame has an odd number of 1 bits. If one does not match, the game says "Unable to load. Data may be damaged."

The original game checks frames 3 to 59, *The Lion War of the Lions* frames 3 to 63. Neither checks frames 0 to 2, which include the header. `toSaveFile` updates the bits of the frames that were edited.

Three helpers work on a whole save block (`SaveFile.Data` of 7 936 bytes):

| Function | What it does |
| --- | --- |
| `FindBadParityFrames file` | The frames (counted from the start of the block, as above) whose bit does not match their contents, in order. Empty when the save is fine. |
| `IsParityValid file` | `true` when that list is empty. |
| `FixParity file` | A copy with the bit of every checked frame recomputed. The input is not modified. |

`toSaveFile` already keeps the bits right, so these are for saves that did not come from it: a file written by another tool, one you patched byte by byte, or a quick check after saving. Frames 0 to 2 are not checked, because the game does not check them.

```fsharp
open PSXMCL

let file = (MemoryCard.read "save.mcd").Files.[0]

let bad = FinalFantasyTactics.findBadParityFrames file   // frames the game would reject
printfn "valid: %b, bad frames: %d" (FinalFantasyTactics.isParityValid file) bad.Length

let repaired = FinalFantasyTactics.fixParity file        // a copy with every bit recomputed
```

<details>
<summary><b>C#</b></summary>

```csharp
using PSXMCL;

var file = MemoryCard.Read("save.mcd").Files[0];

int[] bad = FinalFantasyTactics.FindBadParityFrames(file);   // frames the game would reject
Console.WriteLine($"valid: {FinalFantasyTactics.IsParityValid(file)}, bad frames: {bad.Length}");

var repaired = FinalFantasyTactics.FixParity(file);          // a copy with every bit recomputed
```

</details>

<details>
<summary><b>Visual Basic .NET</b></summary>

```vb
Imports PSXMCL

Dim file = MemoryCard.Read("save.mcd").Files(0)

Dim bad As Integer() = FinalFantasyTactics.FindBadParityFrames(file)   ' frames the game would reject
Console.WriteLine($"valid: {FinalFantasyTactics.IsParityValid(file)}, bad frames: {bad.Length}")

Dim repaired = FinalFantasyTactics.FixParity(file)                     ' a copy with every bit recomputed
```

</details>

A file that is not 7 936 bytes long makes all three throw `ArgumentException`.

`RawData` keeps a full copy of the save, and `toSaveFile` writes edits on top of that copy. Bytes PSXMCL does not model are therefore written back exactly as they were read.

## Unit record

Each unit is 224 bytes (`FinalFantasyTactics.UnitSize`). Offsets are inside the unit.

| Offset | Size | `UnitStats` field | Notes |
| --- | --- | --- | --- |
| 0x00 | 1 | `CharacterIdentity` | See [identity values](#character-identity) |
| 0x01 | 1 | `PartyId` | `0xFF` means not on the formation screen |
| 0x02 | 1 | `JobId` | |
| 0x03 | 1 | `Palette` | See [palettes](#palette) |
| 0x04 | 1 | `GenderFlags` | See [flags](#gender-flags) |
| 0x05 | 1 | `Birthday` (low 8 bits) | 9-bit day of year, bit 8 is in byte 0x06 |
| 0x06 | 1 | `Zodiac`, `Birthday` bit 8 | Zodiac in the upper nibble, birthday bit 8 in bit 0 |
| 0x07 | 1 | `SecondarySkillset` | `getSkillsetName` gives the name; a few IDs (for example 0x4D and 0x4E, used by Ramza) are not in the source and read as `Unknown skillset` |
| 0x08 | 2 | `ReactionAbility` | Little endian. `getAbilityName` names IDs 0x1A6 to 0x1FD (reaction, support and movement abilities) |
| 0x0A | 2 | `SupportAbility` | Little endian |
| 0x0C | 2 | `MovementAbility` | Little endian |
| 0x0E | 1 | `Head` | Equipment item ID |
| 0x0F | 1 | `Body` | |
| 0x10 | 1 | `Accessory` | |
| 0x11 | 1 | `RightHandWeapon` | |
| 0x12 | 1 | `RightHandShield` | |
| 0x13 | 1 | `LeftHandWeapon` | |
| 0x14 | 1 | `LeftHandShield` | |
| 0x15 | 1 | `Experience` | |
| 0x16 | 1 | `Level` | |
| 0x17 | 1 | `Brave` | |
| 0x18 | 1 | `Faith` | |
| 0x19 | 3 | `RawHp` | 24-bit little endian |
| 0x1C | 3 | `RawMp` | 24-bit |
| 0x1F | 3 | `RawSp` | 24-bit |
| 0x22 | 3 | `RawPa` | 24-bit |
| 0x25 | 3 | `RawMa` | 24-bit |
| 0x28 | 3 | `UnlockedJobs` | Bit-packed, 20 jobs |
| 0x2B | 57 | `JobAbilities` | 19 jobs × 3 bytes (action 1 to 8, action 9 to 16, reaction/support/movement), Mime not included |
| 0x64 | 10 | `JobLevels` | Two jobs per byte, high nibble first |
| 0x6E | 40 | `JobJp` | 20 × `uint16`, current JP, Base to Mime |
| 0x96 | 40 | `TotalJobJp` | 20 × `uint16`, total JP |
| 0xBE | 16 | `Nickname` | FFT text |
| 0xCE | 2 | `NameId` | Little endian |

The unit's own `RawData` (all 224 bytes) is the base for writing. Bits 1 to 3 of byte 0x06 are undocumented; PSXMCL preserves them when it writes the zodiac and birthday back.

`RawHp` to `RawMa` are the stored values, not the numbers shown in game. Values above `0xFFFFFF` are rejected by `withUnitStats`.

### Character identity

| Value | Meaning |
| --- | --- |
| `0x01` to `0x49` | Special (story) characters. Several characters have one ID per incarnation, for example `0x02` is Ramza in chapters 2 and 3 and `0x16` and `0x22` are both Mustadio. |
| `0x80` | Generic male |
| `0x81` | Generic female |
| `0x82` | Monster |

`FinalFantasyTacticsStrings.getCharacterIdentityName` returns the name. An ID it does not know comes back as `Character 0x%02X`. The IDs match the special-character sprite and job IDs in the GameShark handbook.

The `CharacterIdentity` enum holds common constants only. It is not exhaustive, so treat the field as a raw byte.

### Palette

| Value | `Palette` |
| --- | --- |
| 0 | `Default` |
| 1 | `Hokuten` |
| 2 | `Nanten` |
| 3 | `DeathCorps` |
| 4 | `GlabadosChurch` |
| 5 | `Shadows` (renders the sprite black) |

`tryPalette` returns `None` for other values.

### Gender flags

| Bit | Mask | Flag |
| --- | --- | --- |
| 7 | `0x80` | `Male` |
| 6 | `0x40` | `Female` |
| 5 | `0x20` | `Monster` |
| 4 | `0x10` | `JoinAfterEvent` |
| 3 | `0x08` | `LoadFormation` |
| 2 | `0x04` | `IsEgg` |
| 0 | `0x01` | `SaveFormation` |

`FinalFantasyTacticsEnums.hasGenderFlag` and `setGenderFlag` work on the raw byte.

## FFT text encoding

FFT does not use ASCII. Names and nicknames are fixed-length fields in the game's own table:

| Bytes | Character |
| --- | --- |
| `0x00` to `0x09` | `0` to `9` |
| `0x0A` to `0x23` | `A` to `Z` |
| `0x24` to `0x3D` | `a` to `z` |
| `0xFA` | space |
| `0xFE` | end of text |

`encodeMainCharacterName` fills 17 bytes and `encodeUnitNickname` fills 16. Both write the text, then `0xFE`, then pad with `0xFA`, so at most 16 and 15 characters fit. Characters outside the table become spaces. `getMainCharacterName` and `getUnitNickname` stop at the first `0xFE`.
