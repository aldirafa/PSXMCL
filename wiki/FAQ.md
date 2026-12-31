# FAQ

## Which memory card files can I open?

Raw 128 KB images, exactly 131 072 bytes. PSXMCL was tested with `.mcd` files. An image with a header, padding or any other size is rejected with an `ArgumentException` ("Invalid memory card size"). Strip the extra bytes first.

## The card title shows question marks or garbage

Titles are Shift-JIS. PSXMCL registers .NET's code-pages provider on its own, so `TitleFrame.Title` decodes correctly. If you decode `TitleFrame.RawTitle` yourself, call `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` once first, then use code page 932.

## Can I add, delete or move saves on a card?

No. PSXMCL replaces the data of a save that already exists (`MemoryCard.withFileData`). It does not touch the directory, so it cannot create, delete or relocate files.

## Why is `MainCharName` a byte array?

Because FFT stores text in its own character table, not ASCII. Use `encodeMainCharacterName` and `getMainCharacterName`, or `encodeUnitNickname` and `getUnitNickname`. Letters, digits and spaces are supported; anything else becomes a space. Details are on the [FFT Save Format](FFT-Save-Format#fft-text-encoding) page.

## I set a level above 99 (or Brave above 100) and nothing complained

That is deliberate. PSXMCL writes the values you give it and leaves the limits to the application built on top. Validate in your own code if you need to.

## What does throw?

Input that cannot be written safely:

| Situation | Exception |
| --- | --- |
| Card is not 131 072 bytes | `ArgumentException` |
| `withFileData` gets a block outside 1 to 15, a file that is not on the card, or data of the wrong length | `ArgumentException` |
| Save data shorter than 7 048 bytes passed to `load` | `ArgumentException` |
| `withUnit` index outside 0 to 19 | `ArgumentOutOfRangeException` |
| `withUnitStats` value above `0xFFFFFF` | `ArgumentOutOfRangeException` |
| `withUnitNickname` array that is not 16 bytes, `withUnitJobJp` index outside 0 to 19 | `ArgumentException` / `ArgumentOutOfRangeException` |

## Will an edit change bytes I did not ask about?

No. Loading keeps a full copy of the save and the card, and writing puts only your changes on top. A load, `toSaveFile` and `withFileData` with no edits reproduces the card byte for byte (see the [round-trip recipe](Cookbook#check-that-nothing-changed-on-a-round-trip)).

## Why do I write `fft.SaveDate.Item1` in C# and VB?

`SaveDate` is an F# tuple `(month, day)`. C# and VB see it as `Item1` and `Item2`. For the same reason `getSaveDateText` takes two separate arguments: `GetSaveDateText(fft.SaveDate.Item1, fft.SaveDate.Item2)`.

## VB says my variable conflicts with `MemoryCard`

VB is case-insensitive, so `Dim memoryCard = ...` clashes with the `MemoryCard` module. Name the variable `card` instead.

## Why does `RawHp` not match the HP in game?

`RawHp`, `RawMp`, `RawSp`, `RawPa` and `RawMa` are the 24-bit values stored in the save. The game derives the numbers it shows from them. PSXMCL does not convert between the two.

## I gave a Mime abilities and equipment and they do nothing

That is how the game behaves, not a problem with the save. In manual tests the abilities stay in the save but never show up in the game (neither in the menu nor in battle), and the equipment does not show in the equip menu or the formation screen and is ignored. The attribute bonuses (HP, MP, PA, MA and so on) still applied on the formation screen, but were gone on the battle preparation screen and in battle. If you then save from inside the game, the game clears all of that Mime's equipment and abilities. Other jobs keep equipment they cannot normally wear through a save. See [Mime in battle](Battle-Mechanics#mime-in-battle-observed-in-game).

## My unit lost the equipment I edited in

If the job cannot normally wear the item (for example a Dancer in a Robe), the game removes it once you change that unit's abilities on the formation screen. See [Equipment the job cannot use](Battle-Mechanics#equipment-the-job-cannot-use-observed-in-game).

## Some character names appear under two IDs

Use `FinalFantasyTacticsStrings.getCharacterIdentityName`. Several story characters have one ID for each incarnation, so a name such as Mustadio appears under more than one ID. An ID the table does not know is returned as `Character 0x..`.

## How do I keep my real save safe?

Never overwrite the original. Write to a new file (`save_modified.mcd`), try it in an emulator, and replace your save only when it works.

## Something else is wrong

[Open an issue](https://github.com/aldirafa/PSXMCL/issues) and, if you can, say what the card contained. Please do not attach copyrighted game files you are not allowed to share.
