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
let ``withMainCharName copies the array it is given`` () =
    let fft = FinalFantasyTactics.load (loadCard ()).Files.[0]
    let name = FinalFantasyTacticsStrings.encodeMainCharacterName "John"
    let edited = FinalFantasyTactics.withMainCharName name fft
    let before = Array.copy edited.MainCharName
    name.[0] <- 0x00uy // changing the caller's array afterwards must not reach the result
    Assert.Equal<byte[]>(before, edited.MainCharName)
    Assert.NotSame(name, edited.MainCharName)
    Assert.Throws<ArgumentNullException>(fun () -> FinalFantasyTactics.withMainCharName null fft |> ignore) |> ignore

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

// ── Mechanics (formulas and tables from the FFT Battle Mechanics Guide) ───────

module M = FinalFantasyTacticsMechanics

let private loadUnits fileIndex =
    (FinalFantasyTactics.load (loadCard ()).Files.[fileIndex]).Units

[<Fact>]
let ``class table has every class in the guide`` () =
    Assert.Equal(145, (M.getAllClasses ()).Length)
    let squire = (M.tryGetClass 0x4Auy).Value // generic Squire, used in the guide's worked example
    Assert.Equal("Squire", squire.Name)
    Assert.Equal(M.ClassKind.Generic, squire.Kind)
    Assert.Equal(100, squire.Multipliers.Hp)
    Assert.Equal(75, squire.Multipliers.Mp)
    Assert.Equal(11, squire.Growth.Hp)
    Assert.Equal(None, M.tryGetClass 0x00uy)

[<Fact>]
let ``displayed stats follow the guide's female squire example`` () =
    // BMG 7.1: females start with 458752..491519 RHP and 245760..262143 RMP; Squire HPM 100, MPM 75.
    Assert.Equal(28, M.displayedStat 458752u 100)
    Assert.Equal(29, M.displayedStat 491519u 100)
    Assert.Equal(11, M.displayedStat 245760u 75)
    Assert.Equal(11, M.displayedStat 262143u 75)
    Assert.Equal(1, M.displayedStat 0u 100) // never below 1

[<Fact>]
let ``zodiac beasts divide HP and MP by 163840`` () =
    Assert.Equal(10 * M.displayedStat 1638400u 100, M.displayedStatZodiacBeast 1638400u 100)

[<Fact>]
let ``level up and down use the guide's worked example`` () =
    // BMG 7.3: RHP 504000, HPC 11, from level 1 to 2 adds 42000; back down subtracts 45500.
    let up = M.raiseRaw 11 1 504000u
    Assert.Equal(546000u, up)
    Assert.Equal(500500u, M.lowerRaw 11 1 up)
    Assert.Equal(0xFFFFFFu, M.raiseRaw 1 1 0xFFFFFFu) // stays within 24 bits

[<Fact>]
let ``projecting to a higher level only increases raw stats and rejects bad levels`` () =
    let growth = (M.tryGetClass 0x4Auy).Value.Growth
    let start: M.RawStats =
        { RawHp = 500000u; RawMp = 250000u; RawSpeed = 98304u; RawPa = 65536u; RawMa = 81920u }
    let atNinety = M.projectRaw growth 1 90 start
    Assert.True(atNinety.RawHp > start.RawHp && atNinety.RawPa > start.RawPa && atNinety.RawMa > start.RawMa)
    let back = M.projectRaw growth 90 1 atNinety
    Assert.True(back.RawHp < start.RawHp) // up then down in one class loses a little
    Assert.Throws<ArgumentOutOfRangeException>(fun () -> M.projectRaw growth 0 5 start |> ignore) |> ignore

[<Fact>]
let ``projecting a sample unit changes level and raw stats only`` () =
    let u = (loadUnits 0).[1]
    let lower = (M.tryProjectUnitToLevel 50uy u).Value
    Assert.Equal(50uy, lower.Level)
    Assert.True(lower.RawHp < u.RawHp)
    Assert.Equal(u.Brave, lower.Brave)
    Assert.Equal(None, M.tryProjectUnitToLevel 50uy { u with JobId = 0x00uy })

[<Fact>]
let ``initial raw ranges match the guide`` () =
    let male = M.getInitialRawRanges M.Gender.Male
    Assert.Equal(491520u, male.Hp.Min)
    Assert.Equal(524287u, male.Hp.Max)
    let female = M.getInitialRawRanges M.Gender.Female
    Assert.Equal(65536u, female.Pa.Min)
    Assert.Equal(81920u, female.Ma.Max)
    let ramza = M.getRamzaInitialRawRanges ()
    Assert.Equal(81920u, ramza.Pa.Min)
    Assert.Equal(81920u, ramza.Ma.Max)
    let raw: M.RawStats = { RawHp = 500000u; RawMp = 240000u; RawSpeed = 98304u; RawPa = 81920u; RawMa = 65536u }
    Assert.True(M.isWithinInitialRawRanges male raw)
    Assert.False(M.isWithinInitialRawRanges female raw)

[<Fact>]
let ``gender comes from the flag byte`` () =
    Assert.Equal(Some M.Gender.Male, M.tryGetGender 0x90uy)
    Assert.Equal(Some M.Gender.Female, M.tryGetGender 0x40uy)
    Assert.Equal(Some M.Gender.Monster, M.tryGetGender 0x20uy)
    Assert.Equal(None, M.tryGetGender 0x10uy)

[<Fact>]
let ``zodiac chart is symmetric and applies the guide's modifiers`` () =
    let signs =
        [ FinalFantasyTactics.Aries; FinalFantasyTactics.Taurus; FinalFantasyTactics.Gemini
          FinalFantasyTactics.Cancer; FinalFantasyTactics.Leo; FinalFantasyTactics.Virgo
          FinalFantasyTactics.Libra; FinalFantasyTactics.Scorpio; FinalFantasyTactics.Sagittarius
          FinalFantasyTactics.Capricorn; FinalFantasyTactics.Aquarius; FinalFantasyTactics.Pisces
          FinalFantasyTactics.Serpentarius ]

    for a in signs do
        for b in signs do
            Assert.Equal(
                M.getZodiacCompatibility a M.Gender.Male b M.Gender.Female,
                M.getZodiacCompatibility b M.Gender.Female a M.Gender.Male)

    Assert.Equal(M.Compatibility.Good, M.getZodiacCompatibility FinalFantasyTactics.Aries M.Gender.Male FinalFantasyTactics.Leo M.Gender.Male)
    Assert.Equal(M.Compatibility.Bad, M.getZodiacCompatibility FinalFantasyTactics.Aries M.Gender.Male FinalFantasyTactics.Cancer M.Gender.Male)
    // Aries and Libra: worst for the same sex, best for opposite sexes, bad against monsters.
    Assert.Equal(M.Compatibility.Worst, M.getZodiacCompatibility FinalFantasyTactics.Aries M.Gender.Male FinalFantasyTactics.Libra M.Gender.Male)
    Assert.Equal(M.Compatibility.Best, M.getZodiacCompatibility FinalFantasyTactics.Aries M.Gender.Male FinalFantasyTactics.Libra M.Gender.Female)
    Assert.Equal(M.Compatibility.Bad, M.getZodiacCompatibility FinalFantasyTactics.Aries M.Gender.Male FinalFantasyTactics.Libra M.Gender.Monster)
    Assert.Equal(M.Compatibility.Neutral, M.getZodiacCompatibility FinalFantasyTactics.Serpentarius M.Gender.Male FinalFantasyTactics.Aries M.Gender.Female)

    Assert.Equal(125, M.applyZodiac M.Compatibility.Good 100)
    Assert.Equal(150, M.applyZodiac M.Compatibility.Best 100)
    Assert.Equal(75, M.applyZodiac M.Compatibility.Bad 100)
    Assert.Equal(50, M.applyZodiac M.Compatibility.Worst 100)
    Assert.Equal(100, M.applyZodiac M.Compatibility.Neutral 100)
    // BMG 1.3: Death Sentence on a "Good" target is (MA + MA/4) + (30 + 30/4) = MA + MA/4 + 37.
    Assert.Equal(40 + 10 + 37, M.applyZodiac M.Compatibility.Good 40 + M.applyZodiac M.Compatibility.Good 30)

[<Fact>]
let ``experience follows the guide's formula and death-modifier table`` () =
    Assert.Equal(13, M.calculateExp 53 50 false)
    Assert.Equal(26, M.calculateExp 53 50 true)
    Assert.Equal(1, M.calculateExp 1 99 false) // never below 1
    Assert.Equal(23, M.calculateExpOnKill 53 50 false 0)
    Assert.Equal(13, M.calculateExpOnKill 53 50 false 1)
    Assert.Equal(9, M.calculateExpOnKill 53 50 false 2)
    Assert.Equal(6, M.calculateExpOnKill 53 50 false 5)
    Assert.Equal(5, M.calculateExpOnKill 53 50 false 6)
    Assert.Equal(5, M.calculateExpOnKill 53 50 false 40)
    Assert.Throws<ArgumentOutOfRangeException>(fun () -> M.calculateExpOnKill 53 50 false -1 |> ignore) |> ignore

[<Fact>]
let ``job points and job levels follow the guide`` () =
    Assert.Equal(8 + 2 * 3 + 99 / 4, M.calculateJp 3 99 false)
    Assert.Equal((8 + 2 * 3 + 99 / 4) * 3 / 2, M.calculateJp 3 99 true)
    Assert.Equal(7, M.calculateSharedJp 30)
    Assert.Equal(0, M.getJobLevel 99)
    Assert.Equal(1, M.getJobLevel 100)
    Assert.Equal(2, M.getJobLevel 349)
    Assert.Equal(3, M.getJobLevel 350)
    Assert.Equal(7, M.getJobLevel 2099)
    Assert.Equal(8, M.getJobLevel 2100)
    Assert.Equal(8, M.getJobLevel 65535)

[<Fact>]
let ``job levels stored in the sample save agree with the guide except in the dancer slot`` () =
    // JobLevels holds two jobs per byte, high nibble first. In the sample cards every pair matches the
    // total-JP thresholds from the guide except a few in slot 18 (the Dancer slot); that one is left to the caller.
    for fileIndex in [ 0; 1 ] do
        for u in loadUnits fileIndex do
            for j in 0 .. 19 do
                if j <> 18 then
                    let packed = u.JobLevels.[j / 2]
                    let stored = if j % 2 = 0 then int (packed >>> 4) else int (packed &&& 0xFuy)
                    Assert.Equal(stored, M.getJobLevel (int u.TotalJobJp.[j]))

[<Fact>]
let ``equipment bonuses come from the guide`` () =
    let bonus id = (M.tryGetEquipmentBonus id).Value
    Assert.Equal(10, (bonus 0x90uy).Hp) // Leather Helmet
    Assert.Equal(42, (bonus 0xC0uy).Hp) // Wizard Outfit
    Assert.Equal(15, (bonus 0xC0uy).Mp)
    Assert.Equal(2, (bonus 0xCFuy).Pa) // Robe of Lords: PA +2, MA +1
    Assert.Equal(1, (bonus 0xCFuy).Ma)
    Assert.Equal(1, (bonus 0xD0uy).Move) // Battle Boots
    Assert.Equal(1, (bonus 0xD2uy).Jump) // Germinas Boots: Move +1, Jump +1
    Assert.Equal(1, (bonus 0xD2uy).Move)
    Assert.Equal(2, (bonus 0xD8uy).Pa) // Genji Gauntlet
    Assert.Equal(2, (bonus 0xD8uy).Ma)
    Assert.Equal(1, (bonus 0xA7uy).Speed) // Flash Hat: MA +1, Sp +1
    Assert.Equal(88, (bonus 0xA7uy).Hp)
    Assert.Equal(2, (bonus 0x1Euy).Ma) // Rune Blade
    Assert.Equal(1, (bonus 0x88uy).Ma) // Aegis Shield
    Assert.Equal(0, (bonus 0x01uy).Hp) // Dagger: listed, no bonus
    Assert.Equal(1, (bonus 0xEEuy).Ma) // Setiemson: MA +1 (the guide lists the two last accessories in the other order)
    Assert.Equal(0, (bonus 0xEFuy).Ma) // Salty Rage
    Assert.Equal("Setiemson", FinalFantasyTacticsStrings.getItemName 0xEEuy)
    Assert.Equal("Salty Rage", FinalFantasyTacticsStrings.getItemName 0xEFuy)
    Assert.Equal(None, M.tryGetEquipmentBonus 0xFFuy) // empty slot
    Assert.Equal(None, M.tryGetEquipmentBonus 0xF0uy)

[<Fact>]
let ``stats with equipment add the equipped items to the base stats`` () =
    let u = (loadUnits 0).[0]
    let b = (M.tryGetBaseStats u).Value
    let s = (M.tryGetStatsWithEquipment u).Value
    let e = M.getEquipmentBonus u
    Assert.Equal(b.Hp + e.Hp, s.Hp)
    Assert.Equal(b.Ma + e.Ma, s.Ma)
    Assert.Equal(b.Move + e.Move, s.Move)
    // The guide's Soldier Office recruit: Clothes (HP +5) and Leather Hat (HP +8) add 13 HP.
    let recruit = { u with Head = 0x9Duy; Body = 0xBAuy; Accessory = 0xFFuy; RightHandWeapon = 0xFFuy; RightHandShield = 0xFFuy; LeftHandWeapon = 0xFFuy; LeftHandShield = 0xFFuy }
    Assert.Equal(13, (M.getEquipmentBonus recruit).Hp)
    Assert.Equal(0, (M.getEquipmentBonus recruit).Mp)

[<Fact>]
let ``sample units get plausible displayed stats`` () =
    for fileIndex in [ 0; 1 ] do
        for u in (loadUnits fileIndex) |> Array.take 6 do
            let s = (M.tryGetStatsWithEquipment u).Value
            Assert.InRange(s.Hp, 1, 1999)
            Assert.InRange(s.Pa, 1, 99)
            Assert.InRange(s.Speed, 1, 99)

[<Fact>]
let ``brave and faith ranges and permanent gains follow the guide`` () =
    let start = M.getInitialBraveFaithRange M.BraveFaithOrigin.GameStart
    Assert.Equal(45, start.Min)
    Assert.Equal(74, start.Max)
    Assert.Equal(start, M.getInitialBraveFaithRange M.BraveFaithOrigin.RandomEnemy)
    let office = M.getInitialBraveFaithRange M.BraveFaithOrigin.SoldierOffice
    Assert.Equal(40, office.Min)
    Assert.Equal(70, office.Max)
    Assert.Equal(office, M.getInitialBraveFaithRange M.BraveFaithOrigin.MonsterEgg)
    Assert.Throws<ArgumentOutOfRangeException>(fun () ->
        M.getInitialBraveFaithRange (enum<M.BraveFaithOrigin> 9) |> ignore)
    |> ignore
    Assert.Equal(2, M.calculatePermanentGain 50 58)
    Assert.Equal(1, M.calculatePermanentGain 50 57)
    Assert.Equal(0, M.calculatePermanentGain 50 53)
    Assert.Equal(-2, M.calculatePermanentGain 50 42)
    Assert.Equal(0, M.calculatePermanentGain 50 47) // truncates toward zero, as the game does

[<Fact>]
let ``brave and faith limits decide who stays in the party`` () =
    Assert.True(M.isChicken 9)
    Assert.False(M.isChicken 10)
    Assert.Equal(M.PartyStanding.Leaves, M.getBraveStanding 5)
    Assert.Equal(M.PartyStanding.Warning, M.getBraveStanding 6)
    Assert.Equal(M.PartyStanding.Warning, M.getBraveStanding 15)
    Assert.Equal(M.PartyStanding.Safe, M.getBraveStanding 16)
    Assert.Equal(M.PartyStanding.Safe, M.getFaithStanding 84)
    Assert.Equal(M.PartyStanding.Warning, M.getFaithStanding 85)
    Assert.Equal(M.PartyStanding.Warning, M.getFaithStanding 94)
    Assert.Equal(M.PartyStanding.Leaves, M.getFaithStanding 95)

[<Fact>]
let ``game time is shown as hours, minutes and seconds`` () =
    let clock = FinalFantasyTacticsStrings.getGameTimeClockText
    Assert.Equal("00:00:00", clock 0u)
    Assert.Equal("00:01:01", clock 61u)
    Assert.Equal("99:59:59", clock 359999u)
    Assert.Equal("100:00:00", clock 360000u) // hours are not wrapped
    Assert.Equal("1193046:28:15", clock UInt32.MaxValue)
    // the two saves on the sample card show 59:05:40 and 39:31:01 in their titles
    let sampleTimes = [ 0; 1 ] |> List.map (fun i -> clock (FinalFantasyTactics.load (loadCard ()).Files.[i]).GameTime)
    Assert.Equal<string list>([ "59:05:40"; "39:31:01" ], sampleTimes)
    Assert.Equal("212740", FinalFantasyTacticsStrings.getGameTimeText 212740u) // the raw text stays as it was

[<Fact>]
let ``skillset and ability names come from the handbook`` () =
    let skillset = FinalFantasyTacticsStrings.getSkillsetName
    let ability = FinalFantasyTacticsStrings.getAbilityName
    Assert.Equal("Basic Skill", skillset 0x05uy)
    Assert.Equal("Dance", skillset 0x17uy)
    Assert.Equal("Holy Sword", skillset 0x21uy)
    Assert.Equal("Unknown skillset 0x4D", skillset 0x4Duy) // not in the source
    Assert.Equal("A Save", ability 0x1A6us)
    Assert.Equal("Reflect", ability 0x1B8us) // the handbook's note in brackets is dropped
    Assert.Equal("Move-Find Item", ability 0x1FDus)
    Assert.Equal("Unknown ability 0x1E4", ability 0x1E4us)
    Assert.Equal("Unknown ability 0x1FE", ability 0x1FEus)
    // every reaction, support and movement ability in the sample saves has a name
    for i in [ 0; 1 ] do
        for u in (FinalFantasyTactics.load (loadCard ()).Files.[i]).Units do
            if u.Level > 0uy && u.JobId < 0x5Auy then
                for id in [ u.ReactionAbility; u.SupportAbility; u.MovementAbility ] do
                    if id <> 0us && id <> 0x1E4us then
                        Assert.DoesNotContain("Unknown", ability id)


// ── War funds ─────────────────────────────────────────────────────────────────

[<Fact>]
let ``war funds are read from the sample saves`` () =
    let funds = (loadCard ()).Files |> Seq.map (fun f -> (FinalFantasyTactics.load f).WarFunds) |> List.ofSeq
    Assert.Equal<uint32 list>([ 2995499u; 1283940u ], funds)

[<Fact>]
let ``editing war funds changes only those 4 bytes`` () =
    let file = (loadCard ()).Files.[0]
    let fft = FinalFantasyTactics.load file

    let edited =
        FinalFantasyTactics.toSaveFile (FinalFantasyTactics.withWarFunds FinalFantasyTactics.MaxWarFunds fft) file

    Assert.Equal(99999999u, (FinalFantasyTactics.load edited).WarFunds)
    let changed = [ for i in 0 .. file.Data.Length - 1 do if file.Data.[i] <> edited.Data.[i] then i ]
    Assert.NotEmpty changed
    Assert.All(changed, (fun i -> Assert.InRange(i, 0x1834, 0x1837)))

[<Fact>]
let ``war funds above the maximum are rejected`` () =
    let fft = FinalFantasyTactics.load (loadCard ()).Files.[0]

    Assert.Throws<ArgumentOutOfRangeException>(fun () ->
        FinalFantasyTactics.withWarFunds 100000000u fft |> ignore)
    |> ignore

// ── What the game needs to load an edited save ────────────────────────────────

/// The game's own check: frames of the whole block (from 3 on) whose parity bit is wrong.
let private framesTheGameRejects (file: MemoryCard.SaveFile) =
    [ for frame in 3..63 do
          let bytes = Array.sub file.Data ((frame - 2) * 128) 128
          let ones = bytes |> Array.sumBy (fun b -> Convert.ToString(int b, 2).Replace("0", "").Length)
          let stored = int (file.Data.[0x18 + frame / 8] >>> (7 - frame % 8)) &&& 1

          if ones % 2 <> stored then
              frame ]

[<Fact>]
let ``saves written by the game pass its parity check`` () =
    for file in (loadCard ()).Files do
        Assert.Empty(framesTheGameRejects file)

[<Fact>]
let ``edited saves pass the parity check of the game`` () =
    let file = (loadCard ()).Files.[0]

    for brave in 0uy .. 100uy do
        let fft = FinalFantasyTactics.load file
        let unit = FinalFantasyTactics.withUnitBraveFaith brave 80uy fft.Units.[1]

        let edited =
            FinalFantasyTactics.toSaveFile
                (fft
                 |> FinalFantasyTactics.withUnit 1 unit
                 |> FinalFantasyTactics.withWarFunds (uint32 brave * 1001u)
                 |> FinalFantasyTactics.withFurShopQuantity 5uy brave)
                file

        Assert.Empty(framesTheGameRejects edited)

[<Fact>]
let ``date and location are also written where the game loads them`` () =
    let file = (loadCard ()).Files.[0]

    let edited =
        FinalFantasyTactics.toSaveFile
            (FinalFantasyTactics.load file
             |> FinalFantasyTactics.withSaveDate 4uy 22uy
             |> FinalFantasyTactics.withMapPosition 24uy)
            file

    let at offset = BitConverter.ToUInt32(edited.Data, offset)
    Assert.Equal((4u, 22u, 24u), (at 0x183C, at 0x1840, at 0x1848))
    Assert.Empty(framesTheGameRejects edited)

[<Fact>]
let ``writing without edits keeps every byte`` () =
    for file in (loadCard ()).Files do
        Assert.Equal<byte[]>(file.Data, (FinalFantasyTactics.toSaveFile (FinalFantasyTactics.load file) file).Data)

// ── Parity helpers ────────────────────────────────────────────────────────────

/// A copy of a save with one bit flipped inside the given block frame (frame 2 is the first frame of Data).
let private flipBitInFrame (frame: int) (file: MemoryCard.SaveFile) =
    let data = Array.copy file.Data
    data.[(frame - 2) * 128 + 5] <- data.[(frame - 2) * 128 + 5] ^^^ 0x01uy
    { file with Data = data }

[<Fact>]
let ``parity helpers accept the sample saves`` () =
    for file in (loadCard ()).Files do
        Assert.Empty(FinalFantasyTactics.findBadParityFrames file)
        Assert.True(FinalFantasyTactics.isParityValid file)

[<Fact>]
let ``parity helpers find exactly the frames that were damaged`` () =
    let file = (loadCard ()).Files.[0]
    let damaged = file |> flipBitInFrame 3 |> flipBitInFrame 40 |> flipBitInFrame 63
    Assert.Equal<int[]>([| 3; 40; 63 |], FinalFantasyTactics.findBadParityFrames damaged)
    Assert.False(FinalFantasyTactics.isParityValid damaged)

[<Fact>]
let ``parity helpers ignore the frames the game does not check`` () =
    let file = (loadCard ()).Files.[0]
    // frame 2 holds the header (and the bits themselves); a change there is not reported
    Assert.True(FinalFantasyTactics.isParityValid (flipBitInFrame 2 file))

[<Fact>]
let ``fixParity repairs a damaged save and leaves its input alone`` () =
    let file = (loadCard ()).Files.[0]
    let damaged = file |> flipBitInFrame 9 |> flipBitInFrame 50
    let before = Array.copy damaged.Data
    let fixedFile = FinalFantasyTactics.fixParity damaged
    Assert.True(FinalFantasyTactics.isParityValid fixedFile)
    Assert.Equal<byte[]>(before, damaged.Data) // the input is not modified
    Assert.False(FinalFantasyTactics.isParityValid damaged)
    // only the parity bytes changed; the game's own bytes are the same
    let changed = [ for i in 0 .. before.Length - 1 do if before.[i] <> fixedFile.Data.[i] then i ]
    Assert.All(changed, (fun i -> Assert.InRange(i, 0x18, 0x1F)))

[<Fact>]
let ``fixParity on a good save changes nothing`` () =
    for file in (loadCard ()).Files do
        Assert.Equal<byte[]>(file.Data, (FinalFantasyTactics.fixParity file).Data)

[<Fact>]
let ``parity helpers reject data that is not a full save block`` () =
    let file = (loadCard ()).Files.[0]
    let short = { file with Data = Array.sub file.Data 0 7000 }
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.findBadParityFrames short |> ignore) |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.isParityValid short |> ignore) |> ignore
    Assert.Throws<ArgumentException>(fun () -> FinalFantasyTactics.fixParity short |> ignore) |> ignore

[<Fact>]
let ``saves written by toSaveFile pass the parity helpers`` () =
    let file = (loadCard ()).Files.[0]
    let fft = FinalFantasyTactics.load file
    let edited = FinalFantasyTactics.toSaveFile (FinalFantasyTactics.withUnit 1 (FinalFantasyTactics.withUnitBraveFaith 100uy 80uy fft.Units.[1]) fft) file
    Assert.True(FinalFantasyTactics.isParityValid edited)

