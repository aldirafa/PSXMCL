namespace PSXMCL

open System

/// <summary>
/// Battle-mechanics helpers for Final Fantasy Tactics: turning the raw stats stored in a save into
/// the numbers shown in game, projecting level changes, zodiac compatibility, and experience / job-point formulas.
/// </summary>
/// <remarks>
/// <para>
/// The formulas and class/equipment tables come from the FFT Battle Mechanics Guide (BMG) by Aerostar,
/// <see href="https://www.m-l.org/~greerga/fftnet/fftmech/">https://www.m-l.org/~greerga/fftnet/fftmech/</see>.
/// The tables are transcribed by <c>tools/generate_bmg_data.py</c>; credit for the research belongs to the guide's author.
/// </para>
/// <para>
/// Displayed values are not capped; the stored 24-bit raw stats can produce more than a game screen would show.
/// Like the rest of the library, nothing here limits values: the functions compute what the guide describes and
/// leave the decision about legal levels, stats and so on to the application.
/// </para>
/// </remarks>
module FinalFantasyTacticsMechanics =

    // ── Types ─────────────────────────────────────────────────────────────────────

    /// <summary>One value for each of the five stats HP, MP, Speed, PA and MA.</summary>
    type StatBlock =
        { Hp: int
          Mp: int
          Speed: int
          Pa: int
          Ma: int }

    /// <summary>Unscaled "raw" stats as stored in a save (each up to 0xFFFFFF).</summary>
    type RawStats =
        { RawHp: uint32
          RawMp: uint32
          RawSpeed: uint32
          RawPa: uint32
          RawMa: uint32 }

    /// <summary>
    /// The numbers shown in game plus movement. Also used for an equipment bonus, where every field is the amount added.
    /// </summary>
    type BattleStats =
        { Hp: int
          Mp: int
          Speed: int
          Pa: int
          Ma: int
          Move: int
          Jump: int }

    /// <summary>Kind of unit a class is meant for (BMG section 7.4).</summary>
    type ClassKind =
        /// <summary>Special (story) human class.</summary>
        | Special = 0
        /// <summary>Generic human class (base class 0x80 or 0x81).</summary>
        | Generic = 1
        /// <summary>Ordinary monster.</summary>
        | Monster = 2
        /// <summary>Demon-type monster.</summary>
        | Demon = 3
        /// <summary>Lucavi, or a class that works like one.</summary>
        | Lucavi = 4

    /// <summary>A class (job) with the constants that drive stat calculation and growth.</summary>
    type ClassInfo =
        {
            /// <summary>Class ID. This is the value stored as a unit's job ID.</summary>
            Id: byte
            /// <summary>Class name. Several special characters share a name, so look classes up by <see cref="Id"/>.</summary>
            Name: string
            /// <summary>Kind of unit.</summary>
            Kind: ClassKind
            /// <summary>Stat multipliers (HPM, MPM, SpM, PAM, MAM).</summary>
            Multipliers: StatBlock
            /// <summary>Level-up constants C (HPC, MPC, SpC, PAC, MAC). Lower C means faster growth.</summary>
            Growth: StatBlock
            /// <summary>Base Move.</summary>
            Move: int
            /// <summary>Base Jump.</summary>
            Jump: int
            /// <summary>Class evade, in percent.</summary>
            BaseEvade: int
        }

    /// <summary>Gender as it matters for stat ranges and zodiac compatibility.</summary>
    type Gender =
        | Male = 0
        | Female = 1
        | Monster = 2

    /// <summary>An inclusive range of raw values.</summary>
    type RawRange = { Min: uint32; Max: uint32 }

    /// <summary>Range of raw stats a unit can start with at level 1.</summary>
    type InitialRawRanges =
        { Hp: RawRange
          Mp: RawRange
          Speed: RawRange
          Pa: RawRange
          Ma: RawRange }

    /// <summary>How well two zodiac signs get along; it scales damage and success rates.</summary>
    type Compatibility =
        | Neutral = 0
        | Good = 1
        | Bad = 2
        | Best = 3
        | Worst = 4

    /// <summary>Where a unit was generated; each source has its own range of starting Brave and Faith.</summary>
    type BraveFaithOrigin =
        | GameStart = 0
        | RandomEnemy = 1
        | SoldierOffice = 2
        | MonsterEgg = 3

    /// <summary>An inclusive range of Brave or Faith values.</summary>
    type BraveFaithRange = { Min: int; Max: int }

    /// <summary>How a Brave or Faith value stands against the limits that make a unit leave the party.</summary>
    type PartyStanding =
        | Safe = 0
        | Warning = 1
        | Leaves = 2

    // ── Class and equipment tables ────────────────────────────────────────────────

    let private block (a: int[]) : StatBlock =
        { Hp = a.[0]
          Mp = a.[1]
          Speed = a.[2]
          Pa = a.[3]
          Ma = a.[4] }

    let private parseKind =
        function
        | "Special" -> ClassKind.Special
        | "Generic" -> ClassKind.Generic
        | "Monster" -> ClassKind.Monster
        | "Demon" -> ClassKind.Demon
        | _ -> ClassKind.Lucavi

    let private classTable =
        lazy
            (FinalFantasyTacticsMechanicsData.classes
             |> Array.map (fun (id, name, mult, growth, move, jump, evade, kind) ->
                 { Id = id
                   Name = name
                   Kind = parseKind kind
                   Multipliers = block mult
                   Growth = block growth
                   Move = move
                   Jump = jump
                   BaseEvade = evade }))

    let private classById =
        lazy (classTable.Value |> Array.map (fun c -> c.Id, c) |> dict)

    let private equipmentTable =
        lazy
            (FinalFantasyTacticsMechanicsData.equipment
             |> Array.map (fun (id, b) ->
                 id,
                 { Hp = b.[0]
                   Mp = b.[1]
                   Speed = b.[2]
                   Pa = b.[3]
                   Ma = b.[4]
                   Move = b.[5]
                   Jump = b.[6] })
             |> dict)

    /// <summary>Returns every class in the guide, ordered by ID.</summary>
    [<CompiledName("GetAllClasses")>]
    let getAllClasses () : ClassInfo[] = Array.copy classTable.Value

    /// <summary>Looks up a class by the ID stored as a unit's job ID.</summary>
    /// <param name="classId">Class (job) ID.</param>
    /// <returns><c>Some</c> class, or <c>None</c> when the ID is not in the guide (it is <c>null</c> from C#).</returns>
    [<CompiledName("TryGetClass")>]
    let tryGetClass (classId: byte) : ClassInfo option =
        match classById.Value.TryGetValue classId with
        | true, c -> Some c
        | _ -> None

    /// <summary>Looks up what an item adds to a unit's stats while equipped.</summary>
    /// <param name="itemId">Item ID.</param>
    /// <returns>
    /// <c>Some</c> bonus (all zero for items without one), or <c>None</c> for IDs that are not equipment in the guide.
    /// </returns>
    [<CompiledName("TryGetEquipmentBonus")>]
    let tryGetEquipmentBonus (itemId: byte) : BattleStats option =
        match equipmentTable.Value.TryGetValue itemId with
        | true, b -> Some b
        | _ -> None

    let private noBonus: BattleStats =
        { Hp = 0
          Mp = 0
          Speed = 0
          Pa = 0
          Ma = 0
          Move = 0
          Jump = 0 }

    let private addBattle (a: BattleStats) (b: BattleStats) : BattleStats =
        { Hp = a.Hp + b.Hp
          Mp = a.Mp + b.Mp
          Speed = a.Speed + b.Speed
          Pa = a.Pa + b.Pa
          Ma = a.Ma + b.Ma
          Move = a.Move + b.Move
          Jump = a.Jump + b.Jump }

    /// <summary>
    /// Adds up the bonuses of everything the unit has equipped (all seven slots).
    /// Empty slots and IDs the guide does not list add nothing.
    /// </summary>
    /// <param name="unit">The unit.</param>
    [<CompiledName("GetEquipmentBonus")>]
    let getEquipmentBonus (unit: FinalFantasyTactics.UnitStats) : BattleStats =
        [ unit.Head
          unit.Body
          unit.Accessory
          unit.RightHandWeapon
          unit.RightHandShield
          unit.LeftHandWeapon
          unit.LeftHandShield ]
        |> List.fold (fun acc id -> addBattle acc (tryGetEquipmentBonus id |> Option.defaultValue noBonus)) noBonus

    // ── Displayed stats ───────────────────────────────────────────────────────────

    /// <summary>
    /// Turns one raw stat into the displayed value without equipment: <c>floor(raw * multiplier / 1638400)</c>, at least 1.
    /// </summary>
    /// <param name="raw">Raw stat (up to 0xFFFFFF).</param>
    /// <param name="multiplier">Class multiplier for that stat.</param>
    /// <remarks>
    /// The guide prints the MA divisor as 1683400, which is a typo of 1638400 (the other four stats use 1638400),
    /// so 1638400 is used for all five.
    /// </remarks>
    [<CompiledName("DisplayedStat")>]
    let displayedStat (raw: uint32) (multiplier: int) : int =
        let value = (uint64 raw * uint64 (max multiplier 0)) / 1638400UL
        max 1 (int value)

    /// <summary>
    /// Like <see cref="displayedStat"/> but with the divisor 163840 that the guide gives for the HP and MP of the
    /// zodiac beasts in the story battles where they are fought.
    /// </summary>
    /// <param name="raw">Raw HP or MP.</param>
    /// <param name="multiplier">Class multiplier for that stat.</param>
    [<CompiledName("DisplayedStatZodiacBeast")>]
    let displayedStatZodiacBeast (raw: uint32) (multiplier: int) : int =
        let value = (uint64 raw * uint64 (max multiplier 0)) / 163840UL
        max 1 (int value)

    /// <summary>Reads the five raw stats of a unit.</summary>
    /// <param name="unit">The unit.</param>
    [<CompiledName("GetRawStats")>]
    let getRawStats (unit: FinalFantasyTactics.UnitStats) : RawStats =
        { RawHp = unit.RawHp
          RawMp = unit.RawMp
          RawSpeed = unit.RawSp
          RawPa = unit.RawPa
          RawMa = unit.RawMa }

    /// <summary>
    /// Computes the displayed stats of raw stats under a class, without equipment.
    /// Move and Jump are the class's base values.
    /// </summary>
    /// <param name="classInfo">The class.</param>
    /// <param name="raw">The raw stats.</param>
    [<CompiledName("CalculateBaseStats")>]
    let calculateBaseStats (classInfo: ClassInfo) (raw: RawStats) : BattleStats =
        let m = classInfo.Multipliers

        { Hp = displayedStat raw.RawHp m.Hp
          Mp = displayedStat raw.RawMp m.Mp
          Speed = displayedStat raw.RawSpeed m.Speed
          Pa = displayedStat raw.RawPa m.Pa
          Ma = displayedStat raw.RawMa m.Ma
          Move = classInfo.Move
          Jump = classInfo.Jump }

    /// <summary>
    /// Displayed stats of a unit from its raw stats and its current class (job ID), without equipment.
    /// </summary>
    /// <param name="unit">The unit.</param>
    /// <returns><c>None</c> when the unit's job ID is not a class in the guide.</returns>
    [<CompiledName("TryGetBaseStats")>]
    let tryGetBaseStats (unit: FinalFantasyTactics.UnitStats) : BattleStats option =
        tryGetClass unit.JobId
        |> Option.map (fun c -> calculateBaseStats c (getRawStats unit))

    /// <summary>
    /// Displayed stats of a unit including the bonuses of everything it has equipped.
    /// </summary>
    /// <param name="unit">The unit.</param>
    /// <returns><c>None</c> when the unit's job ID is not a class in the guide.</returns>
    [<CompiledName("TryGetStatsWithEquipment")>]
    let tryGetStatsWithEquipment (unit: FinalFantasyTactics.UnitStats) : BattleStats option =
        tryGetBaseStats unit |> Option.map (addBattle (getEquipmentBonus unit))

    // ── Leveling ──────────────────────────────────────────────────────────────────

    let private checkGrowth (growth: int) (level: int) =
        if level < 1 then
            raise (ArgumentOutOfRangeException("level", level, "Level must be at least 1."))

        if growth < 1 then
            raise (ArgumentOutOfRangeException("growth", growth, "Growth constant C must be at least 1."))

    /// <summary>
    /// Raw stat after levelling up once: <c>raw + floor(raw / (C + level))</c>, kept within 24 bits.
    /// </summary>
    /// <param name="growth">The class constant C for this stat.</param>
    /// <param name="level">The LOWER level, so 50 when going from 50 to 51.</param>
    /// <param name="raw">Raw stat before levelling.</param>
    [<CompiledName("RaiseRaw")>]
    let raiseRaw (growth: int) (level: int) (raw: uint32) : uint32 =
        checkGrowth growth level
        let bonus = raw / uint32 (growth + level)
        min 0xFFFFFFu (raw + bonus)

    /// <summary>
    /// Raw stat after levelling down once: <c>raw - floor(raw / (C + level))</c>.
    /// </summary>
    /// <param name="growth">The class constant C for this stat.</param>
    /// <param name="level">The LOWER level, so 50 when going from 51 to 50.</param>
    /// <param name="raw">Raw stat before levelling.</param>
    /// <remarks>
    /// Levelling up and then down in the same class loses a little, because the two steps use different divisors.
    /// </remarks>
    [<CompiledName("LowerRaw")>]
    let lowerRaw (growth: int) (level: int) (raw: uint32) : uint32 =
        checkGrowth growth level
        raw - raw / uint32 (growth + level)

    /// <summary>
    /// Raw stats after moving from one level to another within the same class, one level at a time.
    /// </summary>
    /// <param name="growth">The class constants C (<see cref="ClassInfo.Growth"/>).</param>
    /// <param name="fromLevel">Starting level.</param>
    /// <param name="toLevel">Target level; may be lower than the start.</param>
    /// <param name="raw">Raw stats at the starting level.</param>
    [<CompiledName("ProjectRaw")>]
    let projectRaw (growth: StatBlock) (fromLevel: int) (toLevel: int) (raw: RawStats) : RawStats =
        if fromLevel < 1 then
            raise (ArgumentOutOfRangeException("fromLevel", fromLevel, "Level must be at least 1."))

        if toLevel < 1 then
            raise (ArgumentOutOfRangeException("toLevel", toLevel, "Level must be at least 1."))

        let step (c: int) (r: uint32) =
            if toLevel >= fromLevel then
                seq { fromLevel .. toLevel - 1 } |> Seq.fold (fun acc lv -> raiseRaw c lv acc) r
            else
                seq { fromLevel - 1 .. -1 .. toLevel } |> Seq.fold (fun acc lv -> lowerRaw c lv acc) r

        { RawHp = step growth.Hp raw.RawHp
          RawMp = step growth.Mp raw.RawMp
          RawSpeed = step growth.Speed raw.RawSpeed
          RawPa = step growth.Pa raw.RawPa
          RawMa = step growth.Ma raw.RawMa }

    /// <summary>
    /// Returns a copy of a unit moved to another level, with its raw stats recalculated as if it had stayed in its
    /// current class the whole time.
    /// </summary>
    /// <param name="targetLevel">New level.</param>
    /// <param name="unit">The unit to copy.</param>
    /// <returns><c>None</c> when the unit's job ID is not a class in the guide.</returns>
    /// <remarks>
    /// This is a projection. In the real game, changing jobs while levelling changes the result (that is how the
    /// level up/down trick works), so it cannot know a unit's history.
    /// </remarks>
    [<CompiledName("TryProjectUnitToLevel")>]
    let tryProjectUnitToLevel (targetLevel: byte) (unit: FinalFantasyTactics.UnitStats) : FinalFantasyTactics.UnitStats option =
        tryGetClass unit.JobId
        |> Option.map (fun c ->
            let r = projectRaw c.Growth (int unit.Level) (int targetLevel) (getRawStats unit)

            { unit with
                Level = targetLevel
                RawHp = r.RawHp
                RawMp = r.RawMp
                RawSp = r.RawSpeed
                RawPa = r.RawPa
                RawMa = r.RawMa })

    // ── Initial raw stats ─────────────────────────────────────────────────────────

    let private range lo hi : RawRange = { Min = lo; Max = hi }
    let private fixedAt v : RawRange = { Min = v; Max = v }

    /// <summary>Raw stat ranges for a new level-1 unit of the given gender (BMG section 7.1).</summary>
    /// <param name="gender">Gender, or <see cref="Gender.Monster"/>.</param>
    [<CompiledName("GetInitialRawRanges")>]
    let getInitialRawRanges (gender: Gender) : InitialRawRanges =
        match gender with
        | Gender.Female ->
            { Hp = range 458752u 491519u
              Mp = range 245760u 262143u
              Speed = fixedAt 98304u
              Pa = fixedAt 65536u
              Ma = fixedAt 81920u }
        | Gender.Monster ->
            { Hp = range 573440u 622591u
              Mp = range 98304u 147455u
              Speed = fixedAt 81920u
              Pa = range 81920u 98303u
              Ma = range 81920u 98303u }
        | _ ->
            { Hp = range 491520u 524287u
              Mp = range 229376u 245759u
              Speed = fixedAt 98304u
              Pa = fixedAt 81920u
              Ma = fixedAt 65536u }

    /// <summary>
    /// Raw stat ranges for Ramza at level 1: a male, except that his PA and MA both start at 81 920.
    /// </summary>
    [<CompiledName("GetRamzaInitialRawRanges")>]
    let getRamzaInitialRawRanges () : InitialRawRanges =
        { getInitialRawRanges Gender.Male with
            Pa = fixedAt 81920u
            Ma = fixedAt 81920u }

    /// <summary>Checks that a value lies in a range, both ends included.</summary>
    [<CompiledName("IsWithinRange")>]
    let isWithinRange (r: RawRange) (value: uint32) = value >= r.Min && value <= r.Max

    /// <summary>Checks whether raw stats fit the ranges a level-1 unit can start with.</summary>
    /// <param name="ranges">Ranges from <see cref="getInitialRawRanges"/>.</param>
    /// <param name="raw">The raw stats to test.</param>
    [<CompiledName("IsWithinInitialRawRanges")>]
    let isWithinInitialRawRanges (ranges: InitialRawRanges) (raw: RawStats) =
        isWithinRange ranges.Hp raw.RawHp
        && isWithinRange ranges.Mp raw.RawMp
        && isWithinRange ranges.Speed raw.RawSpeed
        && isWithinRange ranges.Pa raw.RawPa
        && isWithinRange ranges.Ma raw.RawMa

    /// <summary>Reads the gender from the unit gender-flag byte (male 0x80, female 0x40, monster 0x20).</summary>
    /// <param name="genderFlags">The raw gender-flag byte.</param>
    /// <returns><c>None</c> when none of the three bits is set.</returns>
    [<CompiledName("TryGetGender")>]
    let tryGetGender (genderFlags: byte) : Gender option =
        if genderFlags &&& 0x80uy <> 0uy then Some Gender.Male
        elif genderFlags &&& 0x40uy <> 0uy then Some Gender.Female
        elif genderFlags &&& 0x20uy <> 0uy then Some Gender.Monster
        else None

    // ── Zodiac ────────────────────────────────────────────────────────────────────

    // Order: Aries, Taurus, Gemini, Cancer, Leo, Virgo, Libra, Scorpio, Sagittarius, Capricorn,
    // Aquarius, Pisces, Serpentarius. O neutral, + good, - bad, ? worst (same sex) / best (opposite sex) / bad (monster).
    // The chart in the guide is symmetric.
    let private zodiacChart =
        [| "OOO-+O?O+-OOO"
           "OOOO-+O?O+-OO"
           "OOOOO-+O?O+-O"
           "-OOOOO-+O?O+O"
           "+-OOOOO-+O?OO"
           "O+-OOOOO-+O?O"
           "?O+-OOOOO-+OO"
           "O?O+-OOOOO-+O"
           "+O?O+-OOOOO-O"
           "-+O?O+-OOOOOO"
           "O-+O?O+-OOOOO"
           "OO-+O?O+-OOOO"
           "OOOOOOOOOOOOO" |]

    let private zodiacIndex (z: FinalFantasyTactics.ZodiacSign) =
        match z with
        | FinalFantasyTactics.Aries -> 0
        | FinalFantasyTactics.Taurus -> 1
        | FinalFantasyTactics.Gemini -> 2
        | FinalFantasyTactics.Cancer -> 3
        | FinalFantasyTactics.Leo -> 4
        | FinalFantasyTactics.Virgo -> 5
        | FinalFantasyTactics.Libra -> 6
        | FinalFantasyTactics.Scorpio -> 7
        | FinalFantasyTactics.Sagittarius -> 8
        | FinalFantasyTactics.Capricorn -> 9
        | FinalFantasyTactics.Aquarius -> 10
        | FinalFantasyTactics.Pisces -> 11
        | FinalFantasyTactics.Serpentarius -> 12
        | _ -> -1

    /// <summary>How two units' zodiac signs get along (BMG section 1.3).</summary>
    /// <param name="signA">First unit's sign.</param>
    /// <param name="genderA">First unit's gender.</param>
    /// <param name="signB">Second unit's sign.</param>
    /// <param name="genderB">Second unit's gender.</param>
    /// <remarks>
    /// The chart is symmetric, so the order of the two units does not matter. A "?" cell means worst for the same
    /// sex, best for opposite sexes and bad when either unit is a monster. Unknown signs count as neutral.
    /// </remarks>
    [<CompiledName("GetZodiacCompatibility")>]
    let getZodiacCompatibility
        (signA: FinalFantasyTactics.ZodiacSign)
        (genderA: Gender)
        (signB: FinalFantasyTactics.ZodiacSign)
        (genderB: Gender)
        : Compatibility =
        let a = zodiacIndex signA
        let b = zodiacIndex signB

        if a < 0 || b < 0 then
            Compatibility.Neutral
        else
            match zodiacChart.[a].[b] with
            | '+' -> Compatibility.Good
            | '-' -> Compatibility.Bad
            | '?' ->
                if genderA = Gender.Monster || genderB = Gender.Monster then Compatibility.Bad
                elif genderA = genderB then Compatibility.Worst
                else Compatibility.Best
            | _ -> Compatibility.Neutral

    /// <summary>
    /// Applies a zodiac compatibility to a damage or success-rate term:
    /// good +1/4, best +1/2, bad -1/4, worst -1/2, each rounded down.
    /// </summary>
    /// <param name="compatibility">The compatibility.</param>
    /// <param name="value">The term to modify (not negative).</param>
    [<CompiledName("ApplyZodiac")>]
    let applyZodiac (compatibility: Compatibility) (value: int) : int =
        match compatibility with
        | Compatibility.Good -> value + value / 4
        | Compatibility.Best -> value + value / 2
        | Compatibility.Bad -> value - value / 4
        | Compatibility.Worst -> value - value / 2
        | _ -> value

    // ── Experience and job points ─────────────────────────────────────────────────

    /// <summary>
    /// Experience for an action that does not kill: <c>max(10 + (target level - caster level), 1)</c>, doubled with
    /// Gained Exp-UP (BMG section 6.3).
    /// </summary>
    /// <param name="targetLevel">Target's level.</param>
    /// <param name="casterLevel">Acting unit's level.</param>
    /// <param name="hasExpUp">Whether the acting unit has Gained Exp-UP.</param>
    [<CompiledName("CalculateExp")>]
    let calculateExp (targetLevel: int) (casterLevel: int) (hasExpUp: bool) : int =
        max (10 + (targetLevel - casterLevel)) 1 * (if hasExpUp then 2 else 1)

    /// <summary>
    /// Experience for an action that kills its target. The guide gives a death modifier of +10, 0, -4, -5, -6, -7
    /// and then -8 for the first, second, third ... kill of the same unit in a battle.
    /// </summary>
    /// <param name="targetLevel">Target's level.</param>
    /// <param name="casterLevel">Acting unit's level.</param>
    /// <param name="hasExpUp">Whether the acting unit has Gained Exp-UP.</param>
    /// <param name="previousKills">How many times the target was already killed in this battle (0 for the first kill).</param>
    /// <remarks>
    /// The worked example in the guide uses older modifier values (-1 and so on); its own table, used here, is the
    /// current one.
    /// </remarks>
    [<CompiledName("CalculateExpOnKill")>]
    let calculateExpOnKill (targetLevel: int) (casterLevel: int) (hasExpUp: bool) (previousKills: int) : int =
        if previousKills < 0 then
            raise (ArgumentOutOfRangeException("previousKills", previousKills, "Cannot be negative."))

        let death =
            match previousKills with
            | 0 -> 10
            | 1 -> 0
            | 2 -> -4
            | 3 -> -5
            | 4 -> -6
            | 5 -> -7
            | _ -> -8

        max (10 + (targetLevel - casterLevel) + death) 1 * (if hasExpUp then 2 else 1)

    /// <summary>
    /// Job points for an action: <c>floor(8 + 2 * job level + floor(level / 4))</c>, times 3/2 with Gained JP-UP
    /// (BMG section 6.3).
    /// </summary>
    /// <param name="jobLevel">The acting unit's level in its current job (1 to 8).</param>
    /// <param name="casterLevel">The acting unit's level.</param>
    /// <param name="hasJpUp">Whether the acting unit has Gained JP-UP.</param>
    [<CompiledName("CalculateJp")>]
    let calculateJp (jobLevel: int) (casterLevel: int) (hasJpUp: bool) : int =
        let baseJp = 8 + jobLevel * 2 + casterLevel / 4
        if hasJpUp then baseJp * 3 / 2 else baseJp

    /// <summary>
    /// JP each other party member gets when a unit gains JP: <c>floor(gained / 4)</c>. Pass the JP without the extra
    /// from Gained JP-UP, which the guide says is ignored for sharing.
    /// </summary>
    /// <param name="gainedJp">JP the acting unit gained.</param>
    [<CompiledName("CalculateSharedJp")>]
    let calculateSharedJp (gainedJp: int) : int = gainedJp / 4

    let private jobLevelThresholds = [| 100; 200; 350; 550; 800; 1150; 1550; 2100 |]

    /// <summary>Job level (0 to 8) that follows from the total JP gained in a job (BMG section 6.3).</summary>
    /// <param name="totalJp">Total JP gained in the job.</param>
    /// <remarks>
    /// In the sample save this agrees with the levels stored in <c>UnitStats.JobLevels</c> for every job slot except
    /// slot 18 (Dancer), where the stored level is sometimes one lower. The sample only bounds the Dancer's real
    /// thresholds: level 4 starts above 676 and at or below 709 JP, and level 8 above 2721 and at or below 3000 JP.
    /// Treat the stored value as the game's own bookkeeping.
    /// </remarks>
    [<CompiledName("GetJobLevel")>]
    let getJobLevel (totalJp: int) : int =
        jobLevelThresholds |> Array.filter (fun t -> totalJp >= t) |> Array.length

    // ── Brave and Faith ───────────────────────────────────────────────────────────

    /// <summary>
    /// Range of Brave and Faith a unit is generated with (BMG section 6.10): 45 to 74 at the start of the game and for
    /// random enemies, 40 to 70 for soldier-office recruits and monster eggs.
    /// </summary>
    /// <param name="origin">Where the unit was generated.</param>
    [<CompiledName("GetInitialBraveFaithRange")>]
    let getInitialBraveFaithRange (origin: BraveFaithOrigin) : BraveFaithRange =
        match origin with
        | BraveFaithOrigin.GameStart
        | BraveFaithOrigin.RandomEnemy -> ({ Min = 45; Max = 74 }: BraveFaithRange)
        | BraveFaithOrigin.SoldierOffice
        | BraveFaithOrigin.MonsterEgg -> ({ Min = 40; Max = 70 }: BraveFaithRange)
        | _ -> raise (ArgumentOutOfRangeException("origin", origin, "Unknown origin."))

    /// <summary>
    /// Permanent Brave or Faith change after a battle (BMG section 6.10): the in-battle change divided by four,
    /// truncated toward zero. For every four points gained or lost in battle, one is gained or lost permanently.
    /// </summary>
    /// <param name="valueAtStart">Brave or Faith at the start of the battle.</param>
    /// <param name="valueAtEnd">Brave or Faith at the end of the battle.</param>
    /// <remarks>The result is a change, not a new value; add it to the stored Brave or Faith yourself.</remarks>
    [<CompiledName("CalculatePermanentGain")>]
    let calculatePermanentGain (valueAtStart: int) (valueAtEnd: int) : int = (valueAtEnd - valueAtStart) / 4

    /// <summary>Whether a unit with this in-battle Brave is a Chicken (Brave below 10).</summary>
    /// <param name="brave">In-battle Brave.</param>
    [<CompiledName("IsChicken")>]
    let isChicken (brave: int) : bool = brave < 10

    /// <summary>
    /// How in-battle Brave at the end of a battle affects party membership (BMG section 6.10): 5 or lower leaves,
    /// 6 to 15 sometimes shows a warning.
    /// </summary>
    /// <param name="brave">Brave at the end of the battle.</param>
    /// <remarks>Ramza and guests never leave; the guide's rule does not apply to them, so exclude them yourself.</remarks>
    [<CompiledName("GetBraveStanding")>]
    let getBraveStanding (brave: int) : PartyStanding =
        if brave <= 5 then PartyStanding.Leaves
        elif brave <= 15 then PartyStanding.Warning
        else PartyStanding.Safe

    /// <summary>
    /// How in-battle Faith at the end of a battle affects party membership (BMG section 6.10): 95 or higher leaves,
    /// 85 to 94 sometimes shows a warning.
    /// </summary>
    /// <param name="faith">Faith at the end of the battle.</param>
    /// <remarks>
    /// The guide's introduction says 94 or greater, while its section on Brave and Faith says 95; the section is used.
    /// Ramza and guests never leave; exclude them yourself.
    /// </remarks>
    [<CompiledName("GetFaithStanding")>]
    let getFaithStanding (faith: int) : PartyStanding =
        if faith >= 95 then PartyStanding.Leaves
        elif faith >= 85 then PartyStanding.Warning
        else PartyStanding.Safe
