namespace PSXMCL

open System

/// <summary>
/// Loader and writer for Final Fantasy Tactics save data stored within a PSX memory card
/// <see cref="MemoryCard.SaveFile"/>.
/// </summary>
/// <remarks>
/// <para>
/// An FFT save occupies exactly one memory card block (8 KB).  The block is
/// structured as follows:
/// </para>
/// <list type="bullet">
///   <item><description>Frame 0 (bytes 0x0000–0x007F): title frame ("SC" header, Shift-JIS title, palette).</description></item>
///   <item><description>Frame 1 (bytes 0x0080–0x00FF): icon bitmap (16×16, 4 bpp).</description></item>
///   <item><description>Frames 2–63 (bytes 0x0100–0x1FFF): FFT game data, represented by <see cref="MemoryCard.SaveFile.Data"/>.</description></item>
/// </list>
/// <para>
/// All offset constants in this module are relative to the start of
/// <see cref="MemoryCard.SaveFile.Data"/> (i.e. the fftref.md table offset minus 0x100).
/// </para>
/// </remarks>
module FinalFantasyTactics =

    // ── Save-data offsets (relative to SaveFile.Data, i.e. fftref offset − 0x100) ──

    [<Literal>]
    let private OffMainCharName = 0x0001 // 0x0101 in fftref; 17 bytes

    [<Literal>]
    let private MainCharNameLen = 17

    [<Literal>]
    let private OffMainCharJob = 0x0012 // 0x0112

    [<Literal>]
    let private OffMainCharLevel = 0x0013 // 0x0113

    [<Literal>]
    let private OffDate = 0x0014 // 0x0114; byte 0 = month, byte 1 = day

    [<Literal>]
    let private OffMapPosition = 0x0016 // 0x0116

    [<Literal>]
    let private OffGameTime = 0x0020 // 0x0120; 4 bytes LE

    [<Literal>]
    let private OffWorldStats = 0x0384 // 0x0484; 20 units × 0xE0 bytes

    [<Literal>]
    let private UnitCount = 20

    /// <summary>Size of one real unit record in the save file (224 bytes).</summary>
    [<Literal>]
    let UnitSize = 0xE0

    [<Literal>]
    let private OffPlayerInventory = 0x1504 // 0x1604; 256 bytes

    [<Literal>]
    let private InventorySize = 256

    [<Literal>]
    let private OffFurShopInventory = 0x1604 // 0x1704; 256 bytes

    [<Literal>]
    let private OffWarFunds = 0x1834 // 0x1934; 4 bytes LE

    /// <summary>The most war funds (gil) the game allows.</summary>
    [<Literal>]
    let MaxWarFunds = 99999999u

    // The game loads the date and the location from these copies; the ones in the header
    // are only shown in the list of saves.
    [<Literal>]
    let private OffLoadedMonth = 0x183C // 0x193C; 4 bytes LE

    [<Literal>]
    let private OffLoadedDay = 0x1840 // 0x1940; 4 bytes LE

    [<Literal>]
    let private OffLoadedMapPosition = 0x1848 // 0x1948; 4 bytes LE

    /// One parity bit per 128-byte frame of the whole block, first frame in the highest bit.
    [<Literal>]
    let private OffFrameParity = 0x0018 // 0x0118; 8 bytes

    // A full FFT save block holds 62 frames after the two header frames: 7 936 bytes.
    [<Literal>]
    let private SaveDataSize = 7936

    [<Literal>]
    let private FramesPerBlock = 64

    // The game does not check frames 0 to 2 (title, icon and the header that holds the bits).
    [<Literal>]
    let private FirstCheckedFrame = 3

    [<Literal>]
    let private OffPlayerOptions = 0x1B84 // 0x1C84; 4 bytes

    [<Literal>]
    let private PlayerOptionsSize = 4

    // ── Types ─────────────────────────────────────────────────────────────────────

    /// <summary>Zodiac sign stored in unit byte 0x06 (upper nibble).</summary>
    type ZodiacSign =
        | Aries
        | Taurus
        | Gemini
        | Cancer
        | Leo
        | Virgo
        | Libra
        | Scorpio
        | Sagittarius
        | Capricorn
        | Aquarius
        | Pisces
        | Serpentarius
        | UnknownZodiac of byte

    /// <summary>
    /// Real-unit stats record as stored in the save file world-stats area
    /// (one record per roster slot, 0xE0 bytes each).
    /// </summary>
    /// <remarks>
    /// Fields are decoded from the raw 0xE0-byte block according to fftref.md.
    /// <see cref="RawData"/> preserves the original 0xE0 bytes and is used as the
    /// base buffer when serialising back, so any undocumented fields are round-tripped
    /// transparently.
    /// </remarks>
    type UnitStats =
        {
            /// <summary>Character identity (0x00–0x7F special, 0x80 generic male, 0x81 female, 0x82 monster).</summary>
            CharacterIdentity: byte
            /// <summary>Party ID; 0xFF means the unit is not on the formation screen.</summary>
            PartyId: byte
            /// <summary>Current job ID.</summary>
            JobId: byte
            /// <summary>Palette index.</summary>
            Palette: byte
            /// <summary>
            /// Gender/flag byte.
            /// bit 7 = Male, bit 6 = Female, bit 5 = Monster,
            /// bit 4 = Join after event, bit 3 = Load Formation,
            /// bit 2 = Is Egg, bit 0 = Save Formation.
            /// </summary>
            GenderFlags: byte
            /// <summary>
            /// Birthday encoded as a day-of-year value (9 bits:
            /// low 8 bits from byte 0x05, bit 0 from byte 0x06).
            /// </summary>
            Birthday: uint16
            /// <summary>Zodiac sign (upper nibble of byte 0x06).</summary>
            Zodiac: ZodiacSign
            /// <summary>Secondary skillset ID.</summary>
            SecondarySkillset: byte
            /// <summary>Reaction ability ID (2 bytes at unit offset 0x08).</summary>
            ReactionAbility: uint16
            /// <summary>Support ability ID (2 bytes at unit offset 0x0A).</summary>
            SupportAbility: uint16
            /// <summary>Movement ability ID (2 bytes at unit offset 0x0C).</summary>
            MovementAbility: uint16
            /// <summary>Head equipment item ID.</summary>
            Head: byte
            /// <summary>Body equipment item ID.</summary>
            Body: byte
            /// <summary>Accessory item ID.</summary>
            Accessory: byte
            /// <summary>Right-hand weapon item ID.</summary>
            RightHandWeapon: byte
            /// <summary>Right-hand shield item ID.</summary>
            RightHandShield: byte
            /// <summary>Left-hand weapon item ID.</summary>
            LeftHandWeapon: byte
            /// <summary>Left-hand shield item ID.</summary>
            LeftHandShield: byte
            /// <summary>Current experience points.</summary>
            Experience: byte
            /// <summary>Unit level.</summary>
            Level: byte
            /// <summary>Brave value.</summary>
            Brave: byte
            /// <summary>Faith value.</summary>
            Faith: byte
            /// <summary>Raw HP (24-bit LE at unit offsets 0x19–0x1B).</summary>
            RawHp: uint32
            /// <summary>Raw MP (24-bit LE at unit offsets 0x1C–0x1E).</summary>
            RawMp: uint32
            /// <summary>Raw SP (24-bit LE at unit offsets 0x1F–0x21).</summary>
            RawSp: uint32
            /// <summary>Raw PA (24-bit LE at unit offsets 0x22–0x24).</summary>
            RawPa: uint32
            /// <summary>Raw MA (24-bit LE at unit offsets 0x25–0x27).</summary>
            RawMa: uint32
            /// <summary>Unlocked-jobs flags (3 bytes at unit offsets 0x28–0x2A; bit-packed, 20 jobs).</summary>
            UnlockedJobs: byte[]
            /// <summary>
            /// Job action-ability and R/S/M learn flags (57 bytes at unit offsets 0x2B–0x63;
            /// 19 jobs x 3 bytes each: action 1-8, action 9-16, R/S/M; not including Mime).
            /// </summary>
            JobAbilities: byte[]
            /// <summary>
            /// Job levels (10 bytes at unit offsets 0x64–0x6D;
            /// 2 jobs packed per byte: high nibble = first job, low nibble = second).
            /// </summary>
            JobLevels: byte[]
            /// <summary>
            /// Current JP for each of 20 jobs (uint16 LE each; Base through Mime,
            /// at unit offsets 0x6E–0x95).
            /// </summary>
            JobJp: uint16[]
            /// <summary>
            /// Total accumulated JP for each of 20 jobs (uint16 LE each;
            /// at unit offsets 0x96–0xBD).
            /// </summary>
            TotalJobJp: uint16[]
            /// <summary>Unit nickname raw bytes (16 bytes at unit offsets 0xBE–0xCD).</summary>
            Nickname: byte[]
            /// <summary>Unit name ID (uint16 LE at unit offsets 0xCE–0xCF).</summary>
            NameId: uint16
            /// <summary>
            /// Full raw 0xE0-byte unit record.
            /// Used as the serialisation base so undocumented fields are preserved.
            /// </summary>
            RawData: byte[]
        }

    /// <summary>
    /// Full FFT save data loaded from a <see cref="MemoryCard.SaveFile"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="RawData"/> is a copy of <see cref="MemoryCard.SaveFile.Data"/> and is used
    /// as the serialisation base so that undocumented regions are round-tripped unchanged.
    /// Call <see cref="toSaveFile"/> to write modified data back to a <see cref="MemoryCard.SaveFile"/>.
    /// </remarks>
    type FftSaveData =
        {
            /// <summary>Main character name (raw bytes, 17 bytes at save-data offset 0x0001).</summary>
            MainCharName: byte[]
            /// <summary>Main character current job ID.</summary>
            MainCharJob: byte
            /// <summary>Main character level.</summary>
            MainCharLevel: byte
            /// <summary>Save date: (month, day).</summary>
            SaveDate: byte * byte
            /// <summary>Party map position.</summary>
            MapPosition: byte
            /// <summary>Game time (4 bytes LE at save-data offset 0x0020).</summary>
            GameTime: uint32
            /// <summary>War funds in gil (4 bytes LE at save-data offset 0x1834).</summary>
            WarFunds: uint32
            /// <summary>Up to 20 roster unit records.</summary>
            Units: UnitStats[]
            /// <summary>
            /// Player shop inventory (256 bytes, one byte per item ID indicating quantity,
            /// at save-data offset 0x1504).
            /// </summary>
            PlayerInventory: byte[]
            /// <summary>
            /// Fur shop inventory (256 bytes, at save-data offset 0x1604).
            /// </summary>
            FurShopInventory: byte[]
            /// <summary>Player options (4 bytes at save-data offset 0x1B84).</summary>
            PlayerOptions: byte[]
            /// <summary>
            /// Full raw copy of <see cref="MemoryCard.SaveFile.Data"/> (7 936 bytes).
            /// Used as the serialisation base; call <see cref="toSaveFile"/> to produce an
            /// updated <see cref="MemoryCard.SaveFile"/>.
            /// </summary>
            RawData: byte[]
        }

    // ── Internal helpers ──────────────────────────────────────────────────────────

    let private readU16LE (buf: byte[]) off = BitConverter.ToUInt16(buf, off)

    let private readU24LE (buf: byte[]) off =
        uint32 buf.[off]
        ||| (uint32 buf.[off + 1] <<< 8)
        ||| (uint32 buf.[off + 2] <<< 16)

    let private readU32LE (buf: byte[]) off = BitConverter.ToUInt32(buf, off)

    let private writeU16LE (buf: byte[]) off (value: uint16) =
        buf.[off] <- byte value
        buf.[off + 1] <- byte (value >>> 8)

    let private writeU24LE (buf: byte[]) off (value: uint32) =
        buf.[off] <- byte (value &&& 0xFFu)
        buf.[off + 1] <- byte ((value >>> 8) &&& 0xFFu)
        buf.[off + 2] <- byte ((value >>> 16) &&& 0xFFu)

    let private writeU32LE (buf: byte[]) off (value: uint32) =
        buf.[off] <- byte (value &&& 0xFFu)
        buf.[off + 1] <- byte ((value >>> 8) &&& 0xFFu)
        buf.[off + 2] <- byte ((value >>> 16) &&& 0xFFu)
        buf.[off + 3] <- byte ((value >>> 24) &&& 0xFFu)

    let private parseZodiac (b: byte) =
        match b &&& 0xF0uy with
        | 0x00uy -> Aries
        | 0x10uy -> Taurus
        | 0x20uy -> Gemini
        | 0x30uy -> Cancer
        | 0x40uy -> Leo
        | 0x50uy -> Virgo
        | 0x60uy -> Libra
        | 0x70uy -> Scorpio
        | 0x80uy -> Sagittarius
        | 0x90uy -> Capricorn
        | 0xA0uy -> Aquarius
        | 0xB0uy -> Pisces
        | 0xC0uy -> Serpentarius
        | v -> UnknownZodiac v

    let private zodiacByte (z: ZodiacSign) =
        match z with
        | Aries -> 0x00uy
        | Taurus -> 0x10uy
        | Gemini -> 0x20uy
        | Cancer -> 0x30uy
        | Leo -> 0x40uy
        | Virgo -> 0x50uy
        | Libra -> 0x60uy
        | Scorpio -> 0x70uy
        | Sagittarius -> 0x80uy
        | Capricorn -> 0x90uy
        | Aquarius -> 0xA0uy
        | Pisces -> 0xB0uy
        | Serpentarius -> 0xC0uy
        | UnknownZodiac v -> v

    let private parseUnit (data: byte[]) baseOff =
        let b off = data.[baseOff + off]

        // Birthday: 8 low bits from byte 0x05, bit 0 from byte 0x06
        let birthday = uint16 (b 0x05) ||| (uint16 (b 0x06 &&& 0x01uy) <<< 8)

        { CharacterIdentity = b 0x00
          PartyId = b 0x01
          JobId = b 0x02
          Palette = b 0x03
          GenderFlags = b 0x04
          Birthday = birthday
          Zodiac = parseZodiac (b 0x06)
          SecondarySkillset = b 0x07
          ReactionAbility = readU16LE data (baseOff + 0x08)
          SupportAbility = readU16LE data (baseOff + 0x0A)
          MovementAbility = readU16LE data (baseOff + 0x0C)
          Head = b 0x0E
          Body = b 0x0F
          Accessory = b 0x10
          RightHandWeapon = b 0x11
          RightHandShield = b 0x12
          LeftHandWeapon = b 0x13
          LeftHandShield = b 0x14
          Experience = b 0x15
          Level = b 0x16
          Brave = b 0x17
          Faith = b 0x18
          RawHp = readU24LE data (baseOff + 0x19)
          RawMp = readU24LE data (baseOff + 0x1C)
          RawSp = readU24LE data (baseOff + 0x1F)
          RawPa = readU24LE data (baseOff + 0x22)
          RawMa = readU24LE data (baseOff + 0x25)
          UnlockedJobs = data.[baseOff + 0x28 .. baseOff + 0x2A]
          JobAbilities = data.[baseOff + 0x2B .. baseOff + 0x63]
          JobLevels = data.[baseOff + 0x64 .. baseOff + 0x6D]
          JobJp = Array.init 20 (fun i -> readU16LE data (baseOff + 0x6E + i * 2))
          TotalJobJp = Array.init 20 (fun i -> readU16LE data (baseOff + 0x96 + i * 2))
          Nickname = data.[baseOff + 0xBE .. baseOff + 0xCD]
          NameId = readU16LE data (baseOff + 0xCE)
          RawData = data.[baseOff .. baseOff + UnitSize - 1] }

    let private serializeUnit (unit: UnitStats) : byte[] =
        let buf = Array.copy unit.RawData

        buf.[0x00] <- unit.CharacterIdentity
        buf.[0x01] <- unit.PartyId
        buf.[0x02] <- unit.JobId
        buf.[0x03] <- unit.Palette
        buf.[0x04] <- unit.GenderFlags

        buf.[0x05] <- byte unit.Birthday
        // byte 0x06: upper nibble = zodiac, bit 0 = birthday overflow bit.
        // Bits 1-3 are undocumented, so keep whatever the original record held.
        buf.[0x06] <-
            zodiacByte unit.Zodiac
            ||| (unit.RawData.[0x06] &&& 0x0Euy)
            ||| (byte (unit.Birthday >>> 8) &&& 0x01uy)

        buf.[0x07] <- unit.SecondarySkillset
        writeU16LE buf 0x08 unit.ReactionAbility
        writeU16LE buf 0x0A unit.SupportAbility
        writeU16LE buf 0x0C unit.MovementAbility

        buf.[0x0E] <- unit.Head
        buf.[0x0F] <- unit.Body
        buf.[0x10] <- unit.Accessory
        buf.[0x11] <- unit.RightHandWeapon
        buf.[0x12] <- unit.RightHandShield
        buf.[0x13] <- unit.LeftHandWeapon
        buf.[0x14] <- unit.LeftHandShield
        buf.[0x15] <- unit.Experience
        buf.[0x16] <- unit.Level
        buf.[0x17] <- unit.Brave
        buf.[0x18] <- unit.Faith

        writeU24LE buf 0x19 unit.RawHp
        writeU24LE buf 0x1C unit.RawMp
        writeU24LE buf 0x1F unit.RawSp
        writeU24LE buf 0x22 unit.RawPa
        writeU24LE buf 0x25 unit.RawMa

        Array.blit unit.UnlockedJobs 0 buf 0x28 (min unit.UnlockedJobs.Length 3)
        Array.blit unit.JobAbilities 0 buf 0x2B (min unit.JobAbilities.Length 57)
        Array.blit unit.JobLevels 0 buf 0x64 (min unit.JobLevels.Length 10)

        if unit.JobJp.Length <> 20 || unit.TotalJobJp.Length <> 20 then
            invalidArg "unit" "JobJp and TotalJobJp must each contain exactly 20 entries."

        for i in 0..19 do
            writeU16LE buf (0x6E + i * 2) unit.JobJp.[i]

        for i in 0..19 do
            writeU16LE buf (0x96 + i * 2) unit.TotalJobJp.[i]

        Array.blit unit.Nickname 0 buf 0xBE (min unit.Nickname.Length 16)
        writeU16LE buf 0xCE unit.NameId

        buf

    // ── Public API ────────────────────────────────────────────────────────────────

    // The parity bit of a frame: 1 when the frame holds an odd number of 1 bits.
    // `frame` counts from the start of the memory-card block, where SaveFile.Data begins at frame 2.
    let private frameParity (data: byte[]) (frame: int) =
        let size = MemoryCard.FrameSize
        let start = (frame - 2) * size

        let ones =
            Seq.sum (seq { for i in start .. start + size - 1 -> Numerics.BitOperations.PopCount(uint32 data.[i]) })

        ones % 2

    let private storedParity (data: byte[]) (frame: int) =
        int (data.[OffFrameParity + frame / 8] >>> (7 - frame % 8)) &&& 1

    let private setParity (data: byte[]) (frame: int) =
        let at = OffFrameParity + frame / 8
        let mask = 0x80uy >>> (frame % 8)
        data.[at] <- if frameParity data frame = 1 then data.[at] ||| mask else data.[at] &&& ~~~mask

    let private checkParityLength (data: byte[]) =
        if data.Length <> SaveDataSize then
            invalidArg "saveFile" (sprintf "Parity covers a full save block of %d bytes, got %d." SaveDataSize data.Length)

    /// Updates the parity bit of every frame that differs from <paramref name="original"/>.
    /// The game refuses to load a save when a bit is wrong. It does not check frames 0 to 2
    /// (title, icon and the header that holds the bits), so those are left alone.
    let private updateFrameParity (original: byte[]) (buf: byte[]) =
        let size = MemoryCard.FrameSize

        for frame in FirstCheckedFrame .. buf.Length / size + 1 do
            let start = (frame - 2) * size // SaveFile.Data begins at frame 2

            if Array.sub buf start size <> Array.sub original start size then
                setParity buf frame

    /// <summary>
    /// Loads FFT save data from a <see cref="MemoryCard.SaveFile"/>.
    /// </summary>
    /// <param name="saveFile">
    /// A save file parsed from a PSX memory card.  Must contain a valid FFT save
    /// (i.e. <see cref="MemoryCard.SaveFile.Data"/> must be at least 7 048 bytes, enough to
    /// reach the player-options area; a full single-block save carries 7 936 bytes).
    /// </param>
    /// <returns>A fully parsed <see cref="FftSaveData"/> value.</returns>
    /// <exception cref="System.ArgumentException">
    /// Thrown when <paramref name="saveFile"/> does not contain enough data to hold
    /// a complete FFT save.
    /// </exception>
    [<CompiledName("Load")>]
    let load (saveFile: MemoryCard.SaveFile) : FftSaveData =
        let d = saveFile.Data
        let minRequired = OffPlayerOptions + PlayerOptionsSize

        if d.Length < minRequired then
            invalidArg
                "saveFile"
                (sprintf
                    "Save file data too short for an FFT save: expected at least %d bytes, got %d"
                    minRequired
                    d.Length)

        { MainCharName = d.[OffMainCharName .. OffMainCharName + MainCharNameLen - 1]
          MainCharJob = d.[OffMainCharJob]
          MainCharLevel = d.[OffMainCharLevel]
          SaveDate = (d.[OffDate], d.[OffDate + 1])
          MapPosition = d.[OffMapPosition]
          GameTime = readU32LE d OffGameTime
          WarFunds = readU32LE d OffWarFunds
          Units = Array.init UnitCount (fun i -> parseUnit d (OffWorldStats + i * UnitSize))
          PlayerInventory = d.[OffPlayerInventory .. OffPlayerInventory + InventorySize - 1]
          FurShopInventory = d.[OffFurShopInventory .. OffFurShopInventory + InventorySize - 1]
          PlayerOptions = d.[OffPlayerOptions .. OffPlayerOptions + PlayerOptionsSize - 1]
          RawData = Array.copy d }

    /// <summary>
    /// Serialises modified <see cref="FftSaveData"/> back into a
    /// <see cref="MemoryCard.SaveFile"/>, returning a new save file with an updated
    /// <see cref="MemoryCard.SaveFile.Data"/> byte array.
    /// </summary>
    /// <param name="fft">The (possibly modified) FFT save data to serialise.</param>
    /// <param name="saveFile">
    /// The original <see cref="MemoryCard.SaveFile"/> whose metadata (directory
    /// entry, title frame, icon frames, block indices) is preserved unchanged.
    /// </param>
    /// <returns>
    /// A new <see cref="MemoryCard.SaveFile"/> whose <c>Data</c> reflects all changes
    /// in <paramref name="fft"/>.  Pass the result to
    /// <see cref="MemoryCard.withFileData"/> and then <see cref="MemoryCard.write"/>
    /// to persist the changes to disk.
    /// </returns>
    [<CompiledName("ToSaveFile")>]
    let toSaveFile (fft: FftSaveData) (saveFile: MemoryCard.SaveFile) : MemoryCard.SaveFile =
        let buf = Array.copy fft.RawData

        Array.blit fft.MainCharName 0 buf OffMainCharName (min fft.MainCharName.Length MainCharNameLen)
        buf.[OffMainCharJob] <- fft.MainCharJob
        buf.[OffMainCharLevel] <- fft.MainCharLevel

        let month, day = fft.SaveDate
        buf.[OffDate] <- month
        buf.[OffDate + 1] <- day
        buf.[OffMapPosition] <- fft.MapPosition

        if month <> fft.RawData.[OffDate] then
            writeU32LE buf OffLoadedMonth (uint32 month)

        if day <> fft.RawData.[OffDate + 1] then
            writeU32LE buf OffLoadedDay (uint32 day)

        if fft.MapPosition <> fft.RawData.[OffMapPosition] then
            writeU32LE buf OffLoadedMapPosition (uint32 fft.MapPosition)

        writeU32LE buf OffGameTime fft.GameTime
        writeU32LE buf OffWarFunds fft.WarFunds

        for i in 0 .. UnitCount - 1 do
            if i < fft.Units.Length then
                let unitBytes = serializeUnit fft.Units.[i]
                Array.blit unitBytes 0 buf (OffWorldStats + i * UnitSize) UnitSize

        Array.blit fft.PlayerInventory 0 buf OffPlayerInventory (min fft.PlayerInventory.Length InventorySize)
        Array.blit fft.FurShopInventory 0 buf OffFurShopInventory (min fft.FurShopInventory.Length InventorySize)
        Array.blit fft.PlayerOptions 0 buf OffPlayerOptions (min fft.PlayerOptions.Length PlayerOptionsSize)
        updateFrameParity fft.RawData buf

        { saveFile with Data = buf }

    /// <summary>
    /// Lists the frames of a save whose parity bit does not match the frame's contents.
    /// </summary>
    /// <param name="saveFile">A full FFT save block (7 936 bytes of <see cref="MemoryCard.SaveFile.Data"/>).</param>
    /// <returns>
    /// Frame numbers counted from the start of the memory-card block (frame 0 is the title, frame 2 the first frame
    /// of <c>Data</c>), in ascending order. Empty when every checked frame is fine. Frames 0 to 2 are not checked,
    /// as the game does not check them.
    /// </returns>
    /// <remarks>
    /// The game refuses to load a save with a wrong bit ("Data may be damaged"). <c>ToSaveFile</c> keeps the bits
    /// right, so use this to check a file written by another tool or one you patched byte by byte.
    /// </remarks>
    /// <exception cref="System.ArgumentException">Thrown when <c>Data</c> is not 7 936 bytes.</exception>
    [<CompiledName("FindBadParityFrames")>]
    let findBadParityFrames (saveFile: MemoryCard.SaveFile) : int[] =
        let d = saveFile.Data
        checkParityLength d

        [| for frame in FirstCheckedFrame .. FramesPerBlock - 1 do
               if frameParity d frame <> storedParity d frame then
                   yield frame |]

    /// <summary>Whether every frame the game checks has a matching parity bit.</summary>
    /// <param name="saveFile">A full FFT save block (7 936 bytes of <see cref="MemoryCard.SaveFile.Data"/>).</param>
    /// <exception cref="System.ArgumentException">Thrown when <c>Data</c> is not 7 936 bytes.</exception>
    [<CompiledName("IsParityValid")>]
    let isParityValid (saveFile: MemoryCard.SaveFile) : bool = (findBadParityFrames saveFile).Length = 0

    /// <summary>
    /// Returns a copy of a save in which the parity bit of every checked frame is recomputed from the frame's contents.
    /// </summary>
    /// <param name="saveFile">A full FFT save block (7 936 bytes of <see cref="MemoryCard.SaveFile.Data"/>).</param>
    /// <remarks>
    /// Use it for a file changed outside PSXMCL. Saves written by <c>ToSaveFile</c> already have correct bits, and the
    /// input is never modified. Frames 0 to 2 are left as they are.
    /// </remarks>
    /// <exception cref="System.ArgumentException">Thrown when <c>Data</c> is not 7 936 bytes.</exception>
    [<CompiledName("FixParity")>]
    let fixParity (saveFile: MemoryCard.SaveFile) : MemoryCard.SaveFile =
        checkParityLength saveFile.Data
        let buf = Array.copy saveFile.Data

        for frame in FirstCheckedFrame .. FramesPerBlock - 1 do
            setParity buf frame

        { saveFile with Data = buf }

    // ── Edit helpers ──────────────────────────────────────────────────────────────
    //
    // F# records can be copied with `{ x with ... }`, but C# and VB.NET cannot do that
    // to an F# record. These helpers return an updated copy so every .NET language can
    // follow the same read → edit → write flow.

    /// <summary>Returns a copy of <paramref name="fft"/> with the main character name bytes replaced.</summary>
    /// <param name="name">Raw name bytes, e.g. from <see cref="FinalFantasyTacticsStrings.encodeMainCharacterName"/>. The array is copied.</param>
    /// <param name="fft">The save data to copy.</param>
    [<CompiledName("WithMainCharName")>]
    let withMainCharName (name: byte[]) (fft: FftSaveData) = { fft with MainCharName = Array.copy name }

    /// <summary>Returns a copy of <paramref name="fft"/> with the main character job ID replaced.</summary>
    /// <param name="jobId">New job ID.</param>
    /// <param name="fft">The save data to copy.</param>
    [<CompiledName("WithMainCharJob")>]
    let withMainCharJob (jobId: byte) (fft: FftSaveData) = { fft with MainCharJob = jobId }

    /// <summary>Returns a copy of <paramref name="fft"/> with the main character level replaced.</summary>
    /// <param name="level">New level.</param>
    /// <param name="fft">The save data to copy.</param>
    [<CompiledName("WithMainCharLevel")>]
    let withMainCharLevel (level: byte) (fft: FftSaveData) = { fft with MainCharLevel = level }

    /// <summary>Returns a copy of <paramref name="fft"/> with the save date replaced.</summary>
    /// <param name="month">Month (1-12).</param>
    /// <param name="day">Day of month.</param>
    /// <param name="fft">The save data to copy.</param>
    [<CompiledName("WithSaveDate")>]
    let withSaveDate (month: byte) (day: byte) (fft: FftSaveData) = { fft with SaveDate = (month, day) }

    /// <summary>Returns a copy of <paramref name="fft"/> with the game-time counter replaced.</summary>
    /// <param name="gameTime">New game-time value.</param>
    /// <param name="fft">The save data to copy.</param>
    [<CompiledName("WithGameTime")>]
    let withGameTime (gameTime: uint32) (fft: FftSaveData) = { fft with GameTime = gameTime }

    /// <summary>Returns a copy of <paramref name="fft"/> with the war funds (gil) replaced.</summary>
    /// <param name="warFunds">Amount in gil, at most <see cref="MaxWarFunds"/>.</param>
    /// <param name="fft">The save data to copy.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">Thrown when <paramref name="warFunds"/> is above <see cref="MaxWarFunds"/>.</exception>
    [<CompiledName("WithWarFunds")>]
    let withWarFunds (warFunds: uint32) (fft: FftSaveData) =
        if warFunds > MaxWarFunds then
            raise (ArgumentOutOfRangeException("warFunds", warFunds, "War funds cannot be above 99999999."))

        { fft with WarFunds = warFunds }

    /// <summary>
    /// Returns a copy of <paramref name="fft"/> in which the roster unit at
    /// <paramref name="index"/> is replaced.
    /// </summary>
    /// <param name="index">Zero-based roster slot (0-19).</param>
    /// <param name="unit">The replacement unit record.</param>
    /// <param name="fft">The save data to copy.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is outside the roster.</exception>
    [<CompiledName("WithUnit")>]
    let withUnit (index: int) (unit: UnitStats) (fft: FftSaveData) =
        if index < 0 || index >= fft.Units.Length then
            raise (ArgumentOutOfRangeException("index", index, "Roster index is outside the unit table."))

        let units = Array.copy fft.Units
        units.[index] <- unit
        { fft with Units = units }

    /// <summary>Returns a copy of <paramref name="fft"/> with the party map position replaced.</summary>
    /// <param name="position">New map position.</param>
    /// <param name="fft">The save data to copy.</param>
    [<CompiledName("WithMapPosition")>]
    let withMapPosition (position: byte) (fft: FftSaveData) = { fft with MapPosition = position }

    /// <summary>Returns a copy of <paramref name="fft"/> with the 4 player-option bytes replaced.</summary>
    /// <param name="options">Exactly 4 bytes.</param>
    /// <param name="fft">The save data to copy.</param>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="options"/> is not 4 bytes long.</exception>
    [<CompiledName("WithPlayerOptions")>]
    let withPlayerOptions (options: byte[]) (fft: FftSaveData) =
        if isNull options || options.Length <> PlayerOptionsSize then
            invalidArg "options" (sprintf "Player options must be exactly %d bytes." PlayerOptionsSize)

        { fft with PlayerOptions = Array.copy options }

    /// <summary>Returns a copy of <paramref name="fft"/> with the whole player inventory table replaced.</summary>
    /// <param name="inventory">Exactly 256 bytes, one quantity per item ID.</param>
    /// <param name="fft">The save data to copy.</param>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="inventory"/> is not 256 bytes long.</exception>
    [<CompiledName("WithPlayerInventory")>]
    let withPlayerInventory (inventory: byte[]) (fft: FftSaveData) =
        if isNull inventory || inventory.Length <> InventorySize then
            invalidArg "inventory" (sprintf "Inventory must be exactly %d bytes." InventorySize)

        { fft with PlayerInventory = Array.copy inventory }

    /// <summary>Returns a copy of <paramref name="fft"/> with the whole fur-shop inventory table replaced.</summary>
    /// <param name="inventory">Exactly 256 bytes, one quantity per item ID.</param>
    /// <param name="fft">The save data to copy.</param>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="inventory"/> is not 256 bytes long.</exception>
    [<CompiledName("WithFurShopInventory")>]
    let withFurShopInventory (inventory: byte[]) (fft: FftSaveData) =
        if isNull inventory || inventory.Length <> InventorySize then
            invalidArg "inventory" (sprintf "Inventory must be exactly %d bytes." InventorySize)

        { fft with FurShopInventory = Array.copy inventory }

    /// <summary>
    /// Returns a copy of <paramref name="fft"/> in which the fur-shop quantity of one item is set.
    /// </summary>
    /// <param name="itemId">Item ID (the index into the fur-shop table).</param>
    /// <param name="quantity">New quantity.</param>
    /// <param name="fft">The save data to copy.</param>
    [<CompiledName("WithFurShopQuantity")>]
    let withFurShopQuantity (itemId: byte) (quantity: byte) (fft: FftSaveData) =
        let inventory = Array.copy fft.FurShopInventory
        inventory.[int itemId] <- quantity
        { fft with FurShopInventory = inventory }

    /// <summary>
    /// Returns a copy of <paramref name="fft"/> in which the player inventory quantity of one item is set.
    /// </summary>
    /// <param name="itemId">Item ID (the index into the inventory table).</param>
    /// <param name="quantity">New quantity.</param>
    /// <param name="fft">The save data to copy.</param>
    [<CompiledName("WithInventoryQuantity")>]
    let withInventoryQuantity (itemId: byte) (quantity: byte) (fft: FftSaveData) =
        let inventory = Array.copy fft.PlayerInventory
        inventory.[int itemId] <- quantity
        { fft with PlayerInventory = inventory }

    // ── Unit edit helpers ─────────────────────────────────────────────────────────
    //
    // Same idea as the save-level helpers above, but for a single roster unit. Combine
    // them with `withUnit` to put the edited unit back into the save. Helpers copy
    // any array they modify; other arrays are shared with the original unit.

    /// <summary>Returns a copy of <paramref name="unit"/> with its level replaced.</summary>
    /// <param name="level">New level.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitLevel")>]
    let withUnitLevel (level: byte) (unit: UnitStats) = { unit with Level = level }

    /// <summary>Returns a copy of <paramref name="unit"/> with its current job replaced.</summary>
    /// <param name="jobId">New job ID.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitJob")>]
    let withUnitJob (jobId: byte) (unit: UnitStats) = { unit with JobId = jobId }

    /// <summary>Returns a copy of <paramref name="unit"/> with its experience replaced.</summary>
    /// <param name="experience">New experience value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitExperience")>]
    let withUnitExperience (experience: byte) (unit: UnitStats) = { unit with Experience = experience }

    /// <summary>Returns a copy of <paramref name="unit"/> with its Brave and Faith replaced.</summary>
    /// <param name="brave">New Brave value.</param>
    /// <param name="faith">New Faith value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitBraveFaith")>]
    let withUnitBraveFaith (brave: byte) (faith: byte) (unit: UnitStats) =
        { unit with
            Brave = brave
            Faith = faith }

    /// <summary>
    /// Returns a copy of <paramref name="unit"/> with its raw HP, MP, SP, PA and MA replaced.
    /// </summary>
    /// <param name="hp">Raw HP (24-bit).</param>
    /// <param name="mp">Raw MP (24-bit).</param>
    /// <param name="sp">Raw SP (24-bit).</param>
    /// <param name="pa">Raw PA (24-bit).</param>
    /// <param name="ma">Raw MA (24-bit).</param>
    /// <param name="unit">The unit to copy.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">Thrown when a value does not fit in 24 bits (above 0xFFFFFF).</exception>
    [<CompiledName("WithUnitStats")>]
    let withUnitStats (hp: uint32) (mp: uint32) (sp: uint32) (pa: uint32) (ma: uint32) (unit: UnitStats) =
        for name, v in [ "hp", hp; "mp", mp; "sp", sp; "pa", pa; "ma", ma ] do
            if v > 0xFFFFFFu then
                raise (ArgumentOutOfRangeException(name, v, "Raw stats are stored in 24 bits (max 0xFFFFFF)."))

        { unit with
            RawHp = hp
            RawMp = mp
            RawSp = sp
            RawPa = pa
            RawMa = ma }

    /// <summary>Returns a copy of <paramref name="unit"/> with its nickname bytes replaced.</summary>
    /// <param name="nickname">
    /// Exactly 16 raw bytes, e.g. from <see cref="FinalFantasyTacticsStrings.encodeUnitNickname"/>.
    /// </param>
    /// <param name="unit">The unit to copy.</param>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="nickname"/> is not 16 bytes long.</exception>
    [<CompiledName("WithUnitNickname")>]
    let withUnitNickname (nickname: byte[]) (unit: UnitStats) =
        if isNull nickname || nickname.Length <> 16 then
            invalidArg "nickname" "Nickname must be exactly 16 bytes."

        { unit with Nickname = Array.copy nickname }

    /// <summary>
    /// Returns a copy of <paramref name="unit"/> in which the current and total JP of one job are set.
    /// </summary>
    /// <param name="jobIndex">Job slot 0-19 (Base, Chemist, Knight, …, Dancer, Mime).</param>
    /// <param name="jp">Current JP for that job.</param>
    /// <param name="totalJp">Total accumulated JP for that job.</param>
    /// <param name="unit">The unit to copy.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">Thrown when <paramref name="jobIndex"/> is outside 0-19.</exception>
    [<CompiledName("WithUnitJobJp")>]
    let withUnitJobJp (jobIndex: int) (jp: uint16) (totalJp: uint16) (unit: UnitStats) =
        if jobIndex < 0 || jobIndex >= 20 then
            raise (ArgumentOutOfRangeException("jobIndex", jobIndex, "Job slot must be 0-19."))

        let current = Array.copy unit.JobJp
        let total = Array.copy unit.TotalJobJp
        current.[jobIndex] <- jp
        total.[jobIndex] <- totalJp

        { unit with
            JobJp = current
            TotalJobJp = total }

    // ── More unit edit helpers (identity, flags, zodiac, abilities, job tables) ───
    //
    // Equipment and ability slots can also be set with FinalFantasyTacticsEnums.setEquipment
    // and setAbility. Typed variants for identity, palette and gender flags live there too.

    /// <summary>Returns a copy of <paramref name="unit"/> with its character identity byte replaced.</summary>
    /// <param name="identity">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitCharacterIdentity")>]
    let withUnitCharacterIdentity (identity: byte) (unit: UnitStats) = { unit with CharacterIdentity = identity }

    /// <summary>Returns a copy of <paramref name="unit"/> with its party ID (0xFF = not on the formation screen) replaced.</summary>
    /// <param name="partyId">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitPartyId")>]
    let withUnitPartyId (partyId: byte) (unit: UnitStats) = { unit with PartyId = partyId }

    /// <summary>Returns a copy of <paramref name="unit"/> with its palette index replaced.</summary>
    /// <param name="palette">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitPalette")>]
    let withUnitPalette (palette: byte) (unit: UnitStats) = { unit with Palette = palette }

    /// <summary>Returns a copy of <paramref name="unit"/> with its raw gender/flag byte replaced.</summary>
    /// <param name="flags">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitGenderFlags")>]
    let withUnitGenderFlags (flags: byte) (unit: UnitStats) = { unit with GenderFlags = flags }

    /// <summary>Returns a copy of <paramref name="unit"/> with its birthday (day of year) replaced.</summary>
    /// <param name="birthday">Day-of-year value; stored in 9 bits, so at most 0x1FF.</param>
    /// <param name="unit">The unit to copy.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">Thrown when <paramref name="birthday"/> is above 0x1FF.</exception>
    [<CompiledName("WithUnitBirthday")>]
    let withUnitBirthday (birthday: uint16) (unit: UnitStats) =
        if birthday > 0x1FFus then
            raise (ArgumentOutOfRangeException("birthday", birthday, "Birthday is stored in 9 bits (max 0x1FF)."))

        { unit with Birthday = birthday }

    /// <summary>Returns a copy of <paramref name="unit"/> with its zodiac sign replaced.</summary>
    /// <param name="zodiac">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitZodiac")>]
    let withUnitZodiac (zodiac: ZodiacSign) (unit: UnitStats) = { unit with Zodiac = zodiac }

    /// <summary>Returns a copy of <paramref name="unit"/> with its secondary skillset ID replaced.</summary>
    /// <param name="skillset">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitSecondarySkillset")>]
    let withUnitSecondarySkillset (skillset: byte) (unit: UnitStats) = { unit with SecondarySkillset = skillset }

    /// <summary>Returns a copy of <paramref name="unit"/> with its reaction ability ID replaced.</summary>
    /// <param name="abilityId">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitReactionAbility")>]
    let withUnitReactionAbility (abilityId: uint16) (unit: UnitStats) = { unit with ReactionAbility = abilityId }

    /// <summary>Returns a copy of <paramref name="unit"/> with its support ability ID replaced.</summary>
    /// <param name="abilityId">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitSupportAbility")>]
    let withUnitSupportAbility (abilityId: uint16) (unit: UnitStats) = { unit with SupportAbility = abilityId }

    /// <summary>Returns a copy of <paramref name="unit"/> with its movement ability ID replaced.</summary>
    /// <param name="abilityId">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitMovementAbility")>]
    let withUnitMovementAbility (abilityId: uint16) (unit: UnitStats) = { unit with MovementAbility = abilityId }

    /// <summary>Returns a copy of <paramref name="unit"/> with its name ID replaced.</summary>
    /// <param name="nameId">New value.</param>
    /// <param name="unit">The unit to copy.</param>
    [<CompiledName("WithUnitNameId")>]
    let withUnitNameId (nameId: uint16) (unit: UnitStats) = { unit with NameId = nameId }

    /// <summary>Returns a copy of <paramref name="unit"/> with its unlocked-jobs flags replaced.</summary>
    /// <param name="unlockedJobs">Exactly 3 bytes.</param>
    /// <param name="unit">The unit to copy.</param>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="unlockedJobs"/> is not 3 bytes long.</exception>
    [<CompiledName("WithUnitUnlockedJobs")>]
    let withUnitUnlockedJobs (unlockedJobs: byte[]) (unit: UnitStats) =
        if isNull unlockedJobs || unlockedJobs.Length <> 3 then
            invalidArg "unlockedJobs" "Unlocked-jobs flags must be exactly 3 bytes."

        { unit with UnlockedJobs = Array.copy unlockedJobs }

    /// <summary>Returns a copy of <paramref name="unit"/> with its job action-ability and R/S/M learn flags replaced.</summary>
    /// <param name="jobAbilities">Exactly 57 bytes.</param>
    /// <param name="unit">The unit to copy.</param>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="jobAbilities"/> is not 57 bytes long.</exception>
    [<CompiledName("WithUnitJobAbilities")>]
    let withUnitJobAbilities (jobAbilities: byte[]) (unit: UnitStats) =
        if isNull jobAbilities || jobAbilities.Length <> 57 then
            invalidArg "jobAbilities" "Job action-ability and R/S/M learn flags must be exactly 57 bytes."

        { unit with JobAbilities = Array.copy jobAbilities }

    /// <summary>Returns a copy of <paramref name="unit"/> with its packed job levels replaced.</summary>
    /// <param name="jobLevels">Exactly 10 bytes.</param>
    /// <param name="unit">The unit to copy.</param>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="jobLevels"/> is not 10 bytes long.</exception>
    [<CompiledName("WithUnitJobLevels")>]
    let withUnitJobLevels (jobLevels: byte[]) (unit: UnitStats) =
        if isNull jobLevels || jobLevels.Length <> 10 then
            invalidArg "jobLevels" "Packed job levels must be exactly 10 bytes."

        { unit with JobLevels = Array.copy jobLevels }
