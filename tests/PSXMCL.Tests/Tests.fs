module PSXMCL.Tests

open System
open System.IO
open Xunit
open PSXMCL

let private samplePath = Path.Combine(AppContext.BaseDirectory, "sample.mcd")
let private loadCard () = MemoryCard.read samplePath

// ── MemoryCard ────────────────────────────────────────────────────────────────

[<Fact>]
let ``reads the sample card`` () =
    let mc = loadCard ()
    Assert.True mc.HeaderValid
    Assert.Equal(2, mc.Files.Length)
    Assert.Equal("BATLWL-94221FFTA", mc.Files.[0].DirectoryEntry.FileName)
    Assert.Equal(7936, mc.Files.[0].Data.Length)

[<Fact>]
let ``decodes the Shift-JIS title instead of falling back to question marks`` () =
    let title = (loadCard ()).Files.[0].TitleFrame.Value.Title
    Assert.DoesNotContain('?', title)
    Assert.StartsWith("ＦＦＴ", title) // full-width Latin, only possible via Shift-JIS

[<Fact>]
let ``rejects a card of the wrong size`` () =
    Assert.Throws<ArgumentException>(fun () -> MemoryCard.readFromBytes (Array.zeroCreate 10) |> ignore)
    |> ignore

[<Fact>]
let ``write then read round-trips the raw bytes`` () =
    let mc = loadCard ()
    let again = MemoryCard.readFromBytes (MemoryCard.writeToBytes mc)
    Assert.Equal<byte[]>(mc.RawData, again.RawData)

[<Fact>]
let ``a cyclic or out-of-range block chain does not throw`` () =
    let raw = Array.copy (loadCard ()).RawData
    // Directory entry 1 (Block 0, Frame 1): point NextBlock at itself, then at a bogus block.
    let setNext value =
        let frame = 1 * MemoryCard.FrameSize
        raw.[frame + 8] <- byte (value &&& 0xFF)
        raw.[frame + 9] <- byte (value >>> 8)

    setNext 0
    Assert.NotEmpty (MemoryCard.readFromBytes raw).Files
    setNext 0x1234
    Assert.NotEmpty (MemoryCard.readFromBytes raw).Files

[<Fact>]
let ``withFileData rejects data of the wrong length`` () =
    let mc = loadCard ()
    let bad = { mc.Files.[0] with Data = Array.zeroCreate 5 }
    Assert.Throws<ArgumentException>(fun () -> MemoryCard.withFileData bad mc |> ignore) |> ignore

[<Fact>]
let ``withFileData rejects a file that is not on the card`` () =
    let mc = loadCard ()
    let stranger = { mc.Files.[0] with BlockIndices = [| 9 |] }
    Assert.Throws<ArgumentException>(fun () -> MemoryCard.withFileData stranger mc |> ignore) |> ignore

// ── FinalFantasyTactics ───────────────────────────────────────────────────────

[<Fact>]
let ``load then toSaveFile reproduces the original save byte for byte`` () =
    let mc = loadCard ()
    let file = mc.Files.[0]
    let fft = FinalFantasyTactics.load file
    let back = FinalFantasyTactics.toSaveFile fft file
    Assert.Equal<byte[]>(file.Data, back.Data)
    let card = MemoryCard.withFileData back mc
    Assert.Equal<byte[]>(mc.RawData, MemoryCard.writeToBytes card)

[<Fact>]
let ``edits survive a full write and re-read`` () =
    let mc = loadCard ()
    let fft = FinalFantasyTactics.load mc.Files.[0]

    let edited =
        fft
        |> FinalFantasyTactics.withMainCharName (FinalFantasyTacticsStrings.encodeMainCharacterName "John")
        |> FinalFantasyTactics.withMainCharLevel 42uy
        |> FinalFantasyTactics.withInventoryQuantity 0x01uy 99uy

    let card = MemoryCard.withFileData (FinalFantasyTactics.toSaveFile edited mc.Files.[0]) mc
    let reread = FinalFantasyTactics.load (MemoryCard.readFromBytes (MemoryCard.writeToBytes card)).Files.[0]
    Assert.Equal("John", FinalFantasyTacticsStrings.getMainCharacterName reread.MainCharName)
    Assert.Equal(42uy, reread.MainCharLevel)
    Assert.Equal(99uy, reread.PlayerInventory.[1])

[<Fact>]
let ``unit serialisation keeps undocumented bits of the zodiac byte`` () =
    let fft = FinalFantasyTactics.load (loadCard ()).Files.[0]
    let u = fft.Units.[0]
    let raw = Array.copy u.RawData
    raw.[0x06] <- raw.[0x06] ||| 0x0Euy
    let fft2 = FinalFantasyTactics.withUnit 0 { u with RawData = raw } fft
    let saved = FinalFantasyTactics.toSaveFile fft2 (loadCard ()).Files.[0]
    let reloaded = FinalFantasyTactics.load saved
    Assert.Equal(0x0Euy, reloaded.Units.[0].RawData.[0x06] &&& 0x0Euy)

[<Fact>]
let ``withUnit rejects an index outside the roster`` () =
    let fft = FinalFantasyTactics.load (loadCard ()).Files.[0]
    Assert.Throws<ArgumentOutOfRangeException>(fun () -> FinalFantasyTactics.withUnit 20 fft.Units.[0] fft |> ignore)
    |> ignore

[<Fact>]
let ``load rejects data that is too short`` () =
    let file = { (loadCard ()).Files.[0] with Data = Array.zeroCreate 100 }
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.load file |> ignore) |> ignore

[<Fact>]
let ``unit helpers edit a copy and survive a save round trip`` () =
    let mc = loadCard ()
    let fft = FinalFantasyTactics.load mc.Files.[0]
    let original = fft.Units.[0]

    let edited =
        original
        |> FinalFantasyTactics.withUnitLevel 50uy
        |> FinalFantasyTactics.withUnitBraveFaith 70uy 65uy
        |> FinalFantasyTactics.withUnitStats 500u 200u 8u 9u 10u
        |> FinalFantasyTactics.withUnitNickname (FinalFantasyTacticsStrings.encodeUnitNickname "Bob")
        |> FinalFantasyTactics.withUnitJobJp 3 1234us 5678us

    // The original is untouched, including its arrays.
    Assert.Equal(original.Level, fft.Units.[0].Level)
    Assert.NotEqual(1234us, fft.Units.[0].JobJp.[3])

    let saved = FinalFantasyTactics.toSaveFile (FinalFantasyTactics.withUnit 0 edited fft) mc.Files.[0]
    let u = (FinalFantasyTactics.load saved).Units.[0]
    Assert.Equal(50uy, u.Level)
    Assert.Equal(70uy, u.Brave)
    Assert.Equal(65uy, u.Faith)
    Assert.Equal(500u, u.RawHp)
    Assert.Equal(10u, u.RawMa)
    Assert.Equal("Bob", FinalFantasyTacticsStrings.getUnitNickname u.Nickname)
    Assert.Equal(1234us, u.JobJp.[3])
    Assert.Equal(5678us, u.TotalJobJp.[3])

[<Fact>]
let ``unit helpers validate their arguments`` () =
    let u = (FinalFantasyTactics.load (loadCard ()).Files.[0]).Units.[0]
    Assert.Throws<ArgumentOutOfRangeException>(fun () -> FinalFantasyTactics.withUnitStats 0x1000000u 0u 0u 0u 0u u |> ignore)
    |> ignore
    Assert.Throws<ArgumentOutOfRangeException>(fun () -> FinalFantasyTactics.withUnitJobJp 20 0us 0us u |> ignore)
    |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.withUnitNickname (Array.zeroCreate 3) u |> ignore)
    |> ignore

[<Fact>]
let ``every unit field can be edited with a helper and survives a save round trip`` () =
    let mc = loadCard ()
    let fft = FinalFantasyTactics.load mc.Files.[0]
    let original = fft.Units.[1]

    let jobLevels = Array.init 10 (fun i -> byte (i + 1))
    let unlocked = [| 1uy; 2uy; 3uy |]
    let abilities = Array.init 57 (fun i -> byte (i + 7))

    let edited =
        original
        |> FinalFantasyTactics.withUnitCharacterIdentity 0x81uy
        |> FinalFantasyTactics.withUnitPartyId 3uy
        |> FinalFantasyTactics.withUnitPalette 2uy
        |> FinalFantasyTactics.withUnitGenderFlags 0x44uy
        |> FinalFantasyTactics.withUnitBirthday 0x1ABus
        |> FinalFantasyTactics.withUnitZodiac FinalFantasyTactics.ZodiacSign.Pisces
        |> FinalFantasyTactics.withUnitSecondarySkillset 9uy
        |> FinalFantasyTactics.withUnitReactionAbility 0x0123us
        |> FinalFantasyTactics.withUnitSupportAbility 0x0145us
        |> FinalFantasyTactics.withUnitMovementAbility 0x0167us
        |> FinalFantasyTactics.withUnitNameId 0x0102us
        |> FinalFantasyTactics.withUnitUnlockedJobs unlocked
        |> FinalFantasyTactics.withUnitJobAbilities abilities
        |> FinalFantasyTactics.withUnitJobLevels jobLevels

    // Source arrays are copied, so later changes to them do not leak in.
    jobLevels.[0] <- 99uy
    Assert.Equal(1uy, edited.JobLevels.[0])

    let saved = FinalFantasyTactics.toSaveFile (FinalFantasyTactics.withUnit 1 edited fft) mc.Files.[0]
    let u = (FinalFantasyTactics.load saved).Units.[1]
    Assert.Equal(0x81uy, u.CharacterIdentity)
    Assert.Equal(3uy, u.PartyId)
    Assert.Equal(2uy, u.Palette)
    Assert.Equal(0x44uy, u.GenderFlags)
    Assert.Equal(0x1ABus, u.Birthday)
    Assert.Equal(FinalFantasyTactics.ZodiacSign.Pisces, u.Zodiac)
    Assert.Equal(9uy, u.SecondarySkillset)
    Assert.Equal(0x0123us, u.ReactionAbility)
    Assert.Equal(0x0145us, u.SupportAbility)
    Assert.Equal(0x0167us, u.MovementAbility)
    Assert.Equal(0x0102us, u.NameId)
    Assert.Equal<byte[]>(unlocked, u.UnlockedJobs)
    Assert.Equal<byte[]>(abilities, u.JobAbilities)
    Assert.Equal<byte[]>(Array.init 10 (fun i -> byte (i + 1)), u.JobLevels)

[<Fact>]
let ``save-level helpers edit a copy and survive a save round trip`` () =
    let mc = loadCard ()
    let fft = FinalFantasyTactics.load mc.Files.[0]
    let table = Array.init 256 (fun i -> byte (i % 7))

    let edited =
        fft
        |> FinalFantasyTactics.withMapPosition 12uy
        |> FinalFantasyTactics.withPlayerOptions [| 1uy; 2uy; 3uy; 4uy |]
        |> FinalFantasyTactics.withPlayerInventory table
        |> FinalFantasyTactics.withFurShopInventory table
        |> FinalFantasyTactics.withFurShopQuantity 0x2Auy 55uy

    Assert.NotEqual(12uy, fft.MapPosition)

    let r = FinalFantasyTactics.load (FinalFantasyTactics.toSaveFile edited mc.Files.[0])
    Assert.Equal(12uy, r.MapPosition)
    Assert.Equal<byte[]>([| 1uy; 2uy; 3uy; 4uy |], r.PlayerOptions)
    Assert.Equal<byte[]>(table, r.PlayerInventory)
    Assert.Equal(55uy, r.FurShopInventory.[0x2A])
    Assert.Equal(table.[1], r.FurShopInventory.[1])

[<Fact>]
let ``new helpers validate their arguments`` () =
    let fft = FinalFantasyTactics.load (loadCard ()).Files.[0]
    let u = fft.Units.[0]
    Assert.Throws<ArgumentOutOfRangeException>(fun () -> FinalFantasyTactics.withUnitBirthday 0x200us u |> ignore)
    |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.withUnitJobLevels (Array.zeroCreate 9) u |> ignore)
    |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.withUnitJobAbilities (Array.zeroCreate 56) u |> ignore)
    |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.withUnitUnlockedJobs (Array.zeroCreate 4) u |> ignore)
    |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.withPlayerOptions (Array.zeroCreate 3) fft |> ignore)
    |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.withPlayerInventory (Array.zeroCreate 255) fft |> ignore)
    |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.withFurShopInventory (Array.zeroCreate 257) fft |> ignore)
    |> ignore

// ── Strings ───────────────────────────────────────────────────────────────────

[<Fact>]
let ``decodes the main character name from the sample save`` () =
    let fft = FinalFantasyTactics.load (loadCard ()).Files.[0]
    Assert.Equal("Ramza", FinalFantasyTacticsStrings.getMainCharacterName fft.MainCharName)

[<Fact>]
let ``name encoding round-trips and fits the buffer`` () =
    let encoded = FinalFantasyTacticsStrings.encodeMainCharacterName "Ramza 2"
    Assert.Equal(17, encoded.Length)
    Assert.Equal("Ramza 2", FinalFantasyTacticsStrings.getMainCharacterName encoded)

    let long = FinalFantasyTacticsStrings.encodeMainCharacterName (String('a', 40))
    Assert.Equal(17, long.Length)
    Assert.Equal(0xFEuy, long.[16])
    Assert.Equal(16, (FinalFantasyTacticsStrings.getMainCharacterName long).Length)

[<Fact>]
let ``nickname encoding stays within 16 bytes`` () =
    let encoded = FinalFantasyTacticsStrings.encodeUnitNickname "Bob"
    Assert.Equal(16, encoded.Length)
    Assert.Equal("Bob", FinalFantasyTacticsStrings.getUnitNickname encoded)

[<Fact>]
let ``formats stacks and unknown ids`` () =
    Assert.Equal("Dagger x3", FinalFantasyTacticsStrings.formatItemStack 1uy 3uy)
    Assert.Equal("Dagger", FinalFantasyTacticsStrings.formatItemStack 1uy 0uy)
    Assert.Equal("01/05", FinalFantasyTacticsStrings.getSaveDateText (1uy, 5uy))

[<Fact>]
let ``sample save unit 0 is Ramza chapter 2-3`` () =
    let fft = FinalFantasyTactics.load (loadCard ()).Files.[0]
    Assert.Equal("Ramza (Chapter 2/3)", FinalFantasyTacticsStrings.getCharacterIdentityName fft.Units.[0].CharacterIdentity)

[<Fact>]
let ``character identity names follow the GameShark table`` () =
    let name = FinalFantasyTacticsStrings.getCharacterIdentityName
    Assert.Equal("Male", name 0x80uy)
    Assert.Equal("Female", name 0x81uy)
    Assert.Equal("Monster", name 0x82uy)
    // One story character, several incarnations.
    Assert.Equal("Mustadio", name 0x16uy)
    Assert.Equal("Mustadio", name 0x22uy)
    Assert.Equal("Rafa", name 0x19uy)
    Assert.Equal("Rafa", name 0x29uy)
    Assert.Equal("Meliadoul", name 0x2Fuy)
    Assert.Equal("Cloud", name 0x32uy)
    Assert.Equal("Character 0x7B", name 0x7Buy)

// ── Enums ─────────────────────────────────────────────────────────────────────

[<Fact>]
let ``gender flags can be set and cleared`` () =
    let open' = FinalFantasyTacticsEnums.GenderFlags.Male
    let v = FinalFantasyTacticsEnums.setGenderFlag FinalFantasyTacticsEnums.GenderFlags.IsEgg true (byte open')
    Assert.True(FinalFantasyTacticsEnums.hasGenderFlag FinalFantasyTacticsEnums.GenderFlags.IsEgg v)
    let v2 = FinalFantasyTacticsEnums.setGenderFlag FinalFantasyTacticsEnums.GenderFlags.IsEgg false v
    Assert.Equal(byte open', v2)

[<Fact>]
let ``palette 5 is the shadows palette`` () =
    Assert.Equal(Some FinalFantasyTacticsEnums.Palette.Shadows, FinalFantasyTacticsEnums.tryPalette 5uy)
    Assert.Equal(None, FinalFantasyTacticsEnums.tryPalette 6uy)

[<Fact>]
let ``typed unit helpers set identity, palette and one gender flag`` () =
    let u = (FinalFantasyTactics.load (loadCard ()).Files.[0]).Units.[1]
    let before = u.GenderFlags

    let edited =
        u
        |> FinalFantasyTacticsEnums.setUnitIdentity FinalFantasyTacticsEnums.CharacterIdentity.GenericFemale
        |> FinalFantasyTacticsEnums.setUnitPalette FinalFantasyTacticsEnums.Palette.Shadows
        |> FinalFantasyTacticsEnums.setUnitGenderFlag FinalFantasyTacticsEnums.GenderFlags.IsEgg true

    Assert.Equal(0x81uy, edited.CharacterIdentity)
    Assert.Equal(5uy, edited.Palette)
    Assert.Equal(before ||| 0x04uy, edited.GenderFlags)

    let cleared = FinalFantasyTacticsEnums.setUnitGenderFlag FinalFantasyTacticsEnums.GenderFlags.IsEgg false edited
    Assert.Equal(before &&& ~~~0x04uy, cleared.GenderFlags)
