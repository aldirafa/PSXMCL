namespace PSXMCL

open System

/// <summary>
/// Presentation helpers for Final Fantasy Tactics save data.
/// </summary>
/// <remarks>
/// This module turns raw save fields into strings suitable for editors and debug UIs.
/// It keeps parsing responsibilities in <see cref="FinalFantasyTactics"/> and only
/// handles lookup/formatting.
/// </remarks>
module FinalFantasyTacticsStrings =

    // ----- Private data and helper functions -----
    let private itemNames =
        [| "None"
           "Dagger"
           "Mythril Knife"
           "Blind Knife"
           "Mage Masher"
           "Platina Dagger"
           "Main Gauche"
           "Orichalcum"
           "Assassin Dagger"
           "Air Knife"
           "Zorlin Shape"
           "Hidden Knife"
           "Ninja Knife"
           "Short Edge"
           "Ninja Edge"
           "Spell Edge"
           "Sasuke Knife"
           "Iga Knife"
           "Koga Knife"
           "Broad Sword"
           "Long Sword"
           "Iron Sword"
           "Mythril Sword"
           "Blood Sword"
           "Coral Sword"
           "Ancient Sword"
           "Sleep Sword"
           "Platinum Sword"
           "Diamond Sword"
           "Ice Brand"
           "Rune Blade"
           "Nagrarock"
           "Materia Blade"
           "Defender"
           "Save the Queen"
           "Excalibur"
           "Ragnarok"
           "Chaos Blade"
           "Asura Knife"
           "Koutetsu Knife"
           "Bizen Boat"
           "Murasame"
           "Heaven's Cloud"
           "Kiyomori"
           "Muramasa"
           "Kikuichimoji"
           "Masamune"
           "Chirijiraden"
           "Battle Axe"
           "Giant Axe"
           "Slasher"
           "Rod"
           "Thunder Rod"
           "Flame Rod"
           "Ice Rod"
           "Poison Rod"
           "Wizard Rod"
           "Dragon Rod"
           "Faith Rod"
           "Oak Staff"
           "White Staff"
           "Healing Staff"
           "Rainbow Staff"
           "Wizard Staff"
           "Gold Staff"
           "Mace of Zeus"
           "Sage Staff"
           "Flail"
           "Flame Whip"
           "Morning Star"
           "Scorpion Tail"
           "Romanda Gun"
           "Mythril Gun"
           "Stone Gun"
           "Blaze Gun"
           "Glacier Gun"
           "Blast Gun"
           "Bow Gun"
           "Night Killer"
           "Cross Bow"
           "Poison Bow"
           "Hunting Bow"
           "Gastrafitis"
           "Long Bow"
           "Silver Bow"
           "Ice Bow"
           "Lightning Bow"
           "Windslash Bow"
           "Mythril Bow"
           "Ultimus Bow"
           "Yoichi Bow"
           "Perseus Bow"
           "Ramia Harp"
           "Bloody Strings"
           "Fairy Harp"
           "Battle Dict"
           "Monster Dict"
           "Papyrus Plate"
           "Madlemgen"
           "Javelin"
           "Spear"
           "Mythril Spear"
           "Partisan"
           "Oberisk"
           "Holy Lance"
           "Dragon Whisker"
           "Javelin"
           "Cypress Rod"
           "Battle Bamboo"
           "Musk Rod"
           "Iron Fan"
           "Gokuu Rod"
           "Ivory Rod"
           "Octagon Rod"
           "Whale Whisker"
           "C Bag"
           "FS Bag"
           "P Bag"
           "H Bag"
           "Persia"
           "Cashmere"
           "Ryozan Silk"
           "Shuriken"
           "Magic Shuriken"
           "Yagyu Darkness"
           "Fire Ball"
           "Water Ball"
           "Lightning Ball"
           "Escutcheon"
           "Buckler"
           "Bronze Shield"
           "Round Shield"
           "Mythril Shield"
           "Gold Shield"
           "Ice Shield"
           "Flame Shield"
           "Aegis Shield"
           "Diamond Shield"
           "Platina Shield"
           "Crystal Shield"
           "Genji Shield"
           "Kaiser Plate"
           "Venetian Shield"
           "Escutcheon"
           "Leather Helmet"
           "Bronze Helmet"
           "Iron Helmet"
           "Barbuta"
           "Mythril Helmet"
           "Gold Helmet"
           "Cross Helmet"
           "Diamond Helmet"
           "Platina Helmet"
           "Circlet"
           "Crystal Helmet"
           "Genji Helmet"
           "Grand Helmet"
           "Leather Hat"
           "Feather Hat"
           "Red Hood"
           "Headgear"
           "Triangle Hat"
           "Green Beret"
           "Twist Headband"
           "Holy Miter"
           "Black Hood"
           "Golden Hairpin"
           "Flash Hat"
           "Thief Hat"
           "Cachusha"
           "Barette"
           "Ribbon"
           "Leather Armor"
           "Linen Cuirass"
           "Bronze Armor"
           "Chain Mail"
           "Mythril Armor"
           "Plate Mail"
           "Gold Armor"
           "Diamond Armor"
           "Platina Armor"
           "Carabini Mail"
           "Crystal Mail"
           "Genji Armor"
           "Reflect Mail"
           "Maximillian"
           "Clothes"
           "Leather Outfit"
           "Leather Vest"
           "Chain Vest"
           "Mythril Vest"
           "Adaman Vest"
           "Wizard Outfit"
           "Brigandine"
           "Judo Outfit"
           "Power Sleeve"
           "Earth Clothes"
           "Secret Clothes"
           "Black Costume"
           "Rubber Costume"
           "Linen Robe"
           "Silk Robe"
           "Wizard Robe"
           "Chameleon Robe"
           "White Robe"
           "Black Robe"
           "Light Robe"
           "Robe of Lords"
           "Battle Boots"
           "Spike Shoes"
           "Germinas Boots"
           "Rubber Shoes"
           "Feather Boots"
           "Sprint Shoes"
           "Red Shoes"
           "Power Wrist"
           "Genji Gauntlet"
           "Magic Gauntlet"
           "Bracer"
           "Reflect Ring"
           "Defense Ring"
           "Magic Ring"
           "Cursed Ring"
           "Angel Ring"
           "Diamond Armlet"
           "Jade Armlet"
           "108 Gems"
           "N-Kai Armlet"
           "Defense Armlet"
           "Small Mantle"
           "Leather Mantle"
           "Wizard Mantle"
           "Elf Mantle"
           "Dracula Mantle"
           "Feather Mantle"
           "Vanish Mantle"
           "Chantage"
           "Cherche"
           "Setiemson"
           "Salty Rage"
           "Potion"
           "Hi-Potion"
           "X-Potion"
           "Ether"
           "Hi-Ether"
           "Elixir"
           "Antidote"
           "Eye Drop"
           "Echo Grass"
           "Maiden's Kiss"
           "Soft"
           "Holy Water"
           "Remedy"
           "Phoenix Down"
           "Unknown item 0xFE"
           "Unknown item 0xFF" |]

    let private jobNames =
        [| "None"
           "Squire"
           "Squire"
           "Squire"
           "Squire"
           "Holy Knight"
           "Arc Knight"
           "Squire"
           "Arc Knight"
           "Lune Knight"
           "Duke"
           "Duke"
           "Princess"
           "Holy Swordsman"
           "High Priest"
           "Dragoner"
           "Holy Priest"
           "Dark Knight"
           "Hell Knight"
           "Bishop"
           "Cleric"
           "Astrologist"
           "Engineer"
           "Dark Knight"
           "Cardinal"
           "Heaven Knight"
           "Hell Knight"
           "Arc Knight"
           "Delita's Sis"
           "Arc Duke"
           "Holy Knight"
           "Temple Knight"
           "White Knight"
           "Arc Witch"
           "Engineer"
           "Bi-Count"
           "Divine Knight"
           "Divine Knight"
           "Knight Blade"
           "Sorcerer"
           "White Knight"
           "Heaven Knight"
           "Divine Knight"
           "Engineer"
           "Cleric"
           "Assassin"
           "Assassin"
           "Divine Knight"
           "Cleric"
           "Phony Saint"
           "Soldier"
           "Arc Knight"
           "Holy Knight"
           "Chemist"
           "Priest"
           "Wizard"
           "Oracle"
           "Oracle"
           "Job 0x3A"
           "Job 0x3B"
           "Warlock"
           "Knight"
           "Angel of Death"
           "Archer"
           "Regulator"
           "Holy Angel"
           "Wizard"
           "Impure King"
           "Time Mage"
           "Ghost of Fury"
           "Oracle"
           "Summoner"
           "Holy Dragon"
           "Arch Angel"
           "Squire"
           "Chemist"
           "Knight"
           "Archer"
           "Monk"
           "Priest (White Mage)"
           "Wizard (Black Mage)"
           "Time Mage"
           "Summoner"
           "Thief"
           "Mediator (Orator)"
           "Oracle (Mystic)"
           "Geomancer"
           "Lancer (Dragoon)"
           "Samurai"
           "Ninja"
           "Calculator (Arithmetician)"
           "Bard"
           "Dancer"
           "Mime"
           "Chocobo"
           "Black Chocobo"
           "Red Chocobo"
           "Goblin"
           "Black Goblin"
           "Gobbledeguck (Gabbledegook)"
           "Bomb"
           "Grenade"
           "Explosive (Exploder)"
           "Red Panther"
           "Cuar (Coeurl)"
           "Vampire (Vampire Cat)"
           "Pisco Demon (Piscodaemon)"
           "Squidlarkin (Squidraken)"
           "Mindflare (Mindflayer)"
           "Skeleton"
           "Bone Snatch (Bonesnatch)"
           "Living Bone (Skeletal Fiend)"
           "Ghoul"
           "Gust (Ghast)"
           "Revnant (Revenant)"
           "Flotiball (Floating Eye)"
           "Ahriman"
           "Plague (Plague Horror)"
           "Juravis (Jura Aevis)"
           "Steel Hawk (Steelhawk)"
           "Cocatoris (Cockatrice)"
           "Uribo (Pig)"
           "Porky (Swine)"
           "Wildbow (Wild Boar)"
           "Woodman (Dryad)"
           "Trent"
           "Taiju (Elder Treant)"
           "Bull Demon (Wisenkin)"
           "Minitaurus (Minotaur)"
           "Sacred (Sekhret)"
           "Morbol (Malboro)"
           "Ochu"
           "Great Morbol (Greater Malboro)"
           "Behemoth"
           "King Behemoth (Behemoth King)"
           "Dark Behemoth"
           "Dragon"
           "Blue Dragon"
           "Red Dragon"
           "Hyudra (Hydra)"
           "Hydra (Greater Hydra)"
           "Tiamat"
           "None (Na-shi)"
           "None (Na-shi)"
           "Byblos"
           "Steel Giant (Automaton)"
           "None (Na-shi)"
           "None (Na-shi)"
           "None (Na-shi)"
           "None (Na-shi)"
           "Apanda (Reaver)"
           "Serpentarius"
           "Holy Dragon"
           "Archaic Demon (Archeodaemon)"
           "Ultima Demon (Ultima Daemon)"
           "Job 0x9B"
           "Job 0x9C"
           "Job 0x9D"
           "Job 0x9E"
           "Job 0x9F"
           "PSP ONLY (Dark Knight)"
           "PSP ONLY (Onion Knight)"
           "PSP ONLY (Sky Pirate)"
           "PSP ONLY (Game Hunter)"
           "PSP ONLY (Onion Knight)"
           "PSP ONLY (Deathknight)"
           "PSP ONLY (Templar)"
           "PSP ONLY (Celebrant)"
           "PSP ONLY (Dark Dragon)"
           "Job 0xA9"
           "Job 0xAA"
           "Job 0xAB"
           "Job 0xAC"
           "Job 0xAD"
           "Job 0xAE"
           "Job 0xAF"
           "Job 0xB0"
           "Job 0xB1"
           "Job 0xB2"
           "Job 0xB3"
           "Job 0xB4"
           "Job 0xB5"
           "Job 0xB6"
           "Job 0xB7"
           "Job 0xB8"
           "Job 0xB9"
           "Job 0xBA"
           "Job 0xBB"
           "Job 0xBC"
           "Job 0xBD"
           "Job 0xBE"
           "Job 0xBF"
           "Job 0xC0"
           "Job 0xC1"
           "Job 0xC2"
           "Job 0xC3"
           "Job 0xC4"
           "Job 0xC5"
           "Job 0xC6"
           "Job 0xC7"
           "Job 0xC8"
           "Job 0xC9"
           "Job 0xCA"
           "Job 0xCB"
           "Job 0xCC"
           "Job 0xCD"
           "Job 0xCE"
           "Job 0xCF"
           "Job 0xD0"
           "Job 0xD1"
           "Job 0xD2"
           "Job 0xD3"
           "Job 0xD4"
           "Job 0xD5"
           "Job 0xD6"
           "Job 0xD7"
           "Job 0xD8"
           "Job 0xD9"
           "Job 0xDA"
           "Job 0xDB"
           "Job 0xDC"
           "Job 0xDD"
           "Job 0xDE"
           "Job 0xDF"
           "Job 0xE0"
           "Job 0xE1"
           "Job 0xE2"
           "Job 0xE3"
           "Job 0xE4"
           "Job 0xE5"
           "Job 0xE6"
           "Job 0xE7"
           "Job 0xE8"
           "Job 0xE9"
           "Job 0xEA"
           "Job 0xEB"
           "Job 0xEC"
           "Job 0xED"
           "Job 0xEE"
           "Job 0xEF"
           "Job 0xF0"
           "Job 0xF1"
           "Job 0xF2"
           "Job 0xF3"
           "Job 0xF4"
           "Job 0xF5"
           "Job 0xF6"
           "Job 0xF7"
           "Job 0xF8"
           "Job 0xF9"
           "Job 0xFA"
           "Job 0xFB"
           "Job 0xFC"
           "Job 0xFD"
           "Job 0xFE"
           "Job 0xFF" |]

    let private lookup (items: string array) (fallback: string) (index: byte) =
        let i = int index
        if i >= 0 && i < items.Length then items.[i] else fallback

    // FFT does not store text as ASCII. Names use the game's own table:
    //   0x00-0x09 = '0'-'9', 0x0A-0x23 = 'A'-'Z', 0x24-0x3D = 'a'-'z',
    //   0xFA = space, 0xFE = end of string (anything after it is padding).
    [<Literal>]
    let private FftSpace = 0xFAuy

    [<Literal>]
    let private FftTerminator = 0xFEuy

    let private decodeFftChar (b: byte) =
        if b <= 0x09uy then char (int '0' + int b)
        elif b <= 0x23uy then char (int 'A' + int b - 0x0A)
        elif b <= 0x3Duy then char (int 'a' + int b - 0x24)
        elif b = FftSpace then ' '
        else '?'

    let private encodeFftChar (c: char) =
        if c >= '0' && c <= '9' then Some(byte c - byte '0')
        elif c >= 'A' && c <= 'Z' then Some(byte c - byte 'A' + 0x0Auy)
        elif c >= 'a' && c <= 'z' then Some(byte c - byte 'a' + 0x24uy)
        elif c = ' ' then Some FftSpace
        else None

    let private decodeFftText (bytes: byte[]) =
        if isNull bytes then
            nullArg "bytes"

        bytes
        |> Array.takeWhile (fun b -> b <> FftTerminator)
        |> Array.map decodeFftChar
        |> String

    /// Encodes text into a fixed-size FFT buffer: characters, a 0xFE terminator, then
    /// space padding. Characters FFT has no glyph for here become spaces.
    let private encodeFftFixed (length: int) (value: string) =
        if length <= 0 then
            invalidArg "length" "Length must be greater than zero."

        let text = if isNull value then "" else value

        let encoded =
            text
            |> Seq.map (fun c -> defaultArg (encodeFftChar c) FftSpace)
            |> Seq.truncate (length - 1) // always leave room for the terminator
            |> Array.ofSeq

        let target = Array.create length FftSpace
        Array.blit encoded 0 target 0 encoded.Length
        target.[encoded.Length] <- FftTerminator
        target

    let private quantityText (quantity: byte) =
        if quantity = 0uy then "" else sprintf "x%u" quantity


    // Special-character IDs (unit byte 0x00; also the matching special job/sprite IDs).
    // Source: Aerostar's GameShark Handbook sprite/job table. 0x39 and 0x3A are listed there
    // only as glitchy/unknown sprites, so they are left out.
    let private specialCharacterNames =
        Map.ofList
            [
                (0x01uy, "Ramza (Chapter 1)")
                (0x02uy, "Ramza (Chapter 2/3)")
                (0x03uy, "Ramza (Chapter 4)")
                (0x04uy, "Delita (Chapter 1)")
                (0x05uy, "Delita (Second Incarnation)")
                (0x06uy, "Delita (Final Incarnation)")
                (0x07uy, "Algus")
                (0x08uy, "Zalbag")
                (0x09uy, "Dycedarg")
                (0x0Auy, "Larg")
                (0x0Buy, "Goltana")
                (0x0Cuy, "Ovelia")
                (0x0Duy, "Orlandu")
                (0x0Euy, "Funeral")
                (0x0Fuy, "Reis (Human)")
                (0x10uy, "Zalmo")
                (0x11uy, "Gafgarion")
                (0x12uy, "Malak")
                (0x13uy, "Simon")
                (0x14uy, "Alma")
                (0x15uy, "Olan")
                (0x16uy, "Mustadio")
                (0x17uy, "Gafgarion")
                (0x18uy, "Draclau")
                (0x19uy, "Rafa")
                (0x1Auy, "Malak")
                (0x1Buy, "Elmdor")
                (0x1Cuy, "Teta")
                (0x1Duy, "Barinten")
                (0x1Euy, "Agrias")
                (0x1Fuy, "Beowulf")
                (0x20uy, "Wiegraf (First Incarnation)")
                (0x21uy, "Balmafula")
                (0x22uy, "Mustadio")
                (0x23uy, "Rudvich")
                (0x24uy, "Vormav")
                (0x25uy, "Rofel")
                (0x26uy, "Izlude")
                (0x27uy, "Kletian")
                (0x28uy, "Wiegraf (Second Incarnation)")
                (0x29uy, "Rafa")
                (0x2Auy, "Meliadoul")
                (0x2Buy, "Balk")
                (0x2Cuy, "Alma")
                (0x2Duy, "Celia")
                (0x2Euy, "Lede")
                (0x2Fuy, "Meliadoul")
                (0x30uy, "Alma")
                (0x31uy, "Ajora")
                (0x32uy, "Cloud")
                (0x33uy, "Zalbag (Possessed)")
                (0x34uy, "Agrias")
                (0x35uy, "Male Chemist")
                (0x36uy, "Male Priest")
                (0x37uy, "Male Wizard")
                (0x38uy, "Male Oracle")
                (0x3Buy, "Lede")
                (0x3Cuy, "Velius")
                (0x3Duy, "Male Knight (Undead)")
                (0x3Euy, "Zalera")
                (0x3Fuy, "Male Archer (Undead)")
                (0x40uy, "Hashmalum")
                (0x41uy, "Altima (First Incarnation)")
                (0x42uy, "Male Wizard (Undead)")
                (0x43uy, "Queklain")
                (0x44uy, "Female Time Mage (Undead)")
                (0x45uy, "Adramelk")
                (0x46uy, "Male Oracle (Undead)")
                (0x47uy, "Female Summoner (Undead)")
                (0x48uy, "Reis (Dragon)")
                (0x49uy, "Altima (Second Incarnation)")
            ]

    // Skillset (command set) names: Aerostar's GameShark Handbook, part 7 (command set table).
    // https://www.m-l.org/~greerga/fftnet/fftmech/ . Several IDs share a name (one per story character).
    let private skillsetNames : Map<byte, string> =
        Map.ofList
            [ (0x00uy, "[none]")
              (0x01uy, "Attack")
              (0x02uy, "Defend")
              (0x03uy, "Equip Change")
              (0x04uy, "[blank]")
              (0x05uy, "Basic Skill")
              (0x06uy, "Item")
              (0x07uy, "Battle Skill")
              (0x08uy, "Charge")
              (0x09uy, "Punch Art")
              (0x0Auy, "White Magic")
              (0x0Buy, "Black Magic")
              (0x0Cuy, "Time Magic")
              (0x0Duy, "Summon Magic")
              (0x0Euy, "Steal")
              (0x0Fuy, "Talk Skill")
              (0x10uy, "Yin Yang Magic")
              (0x11uy, "Elemental")
              (0x12uy, "Jump")
              (0x13uy, "Draw Out")
              (0x14uy, "Throw")
              (0x15uy, "Math Skill")
              (0x16uy, "Sing")
              (0x17uy, "Dance")
              (0x19uy, "Guts")
              (0x1Auy, "Guts")
              (0x1Buy, "Guts")
              (0x1Cuy, "Guts")
              (0x1Duy, "Holy Sword")
              (0x1Euy, "Mighty Sword")
              (0x1Fuy, "Basic Skill")
              (0x20uy, "Dark Sword")
              (0x21uy, "Holy Sword")
              (0x22uy, "Holy Sword")
              (0x23uy, "Magic")
              (0x24uy, "Holy Magic")
              (0x25uy, "Snipe")
              (0x26uy, "Snipe")
              (0x27uy, "Dark Sword")
              (0x28uy, "Holy Sword")
              (0x29uy, "Limit")
              (0x2Auy, "White-aid")
              (0x2Buy, "Dragon")
              (0x2Cuy, "Breath")
              (0x2Duy, "Truth")
              (0x2Euy, "Un-Truth")
              (0x2Fuy, "Starry Heaven")
              (0x30uy, "Holy Sword")
              (0x31uy, "Holy Magic")
              (0x32uy, "Truth")
              (0x33uy, "Battle Skill")
              (0x34uy, "Jump")
              (0x35uy, "Punch Skill")
              (0x36uy, "Use Hand")
              (0x37uy, "Use Hand")
              (0x38uy, "Throw")
              (0x39uy, "Throw")
              (0x3Auy, "Holy Sword")
              (0x3Buy, "Sword Spirit")
              (0x3Cuy, "Mighty Sword")
              (0x3Duy, "All Magic")
              (0x3Euy, "Sword Spirit")
              (0x3Fuy, "Blood Suck")
              (0x40uy, "Mighty Sword")
              (0x41uy, "All Magic")
              (0x42uy, "Mighty Sword")
              (0x43uy, "Mighty Sword")
              (0x44uy, "Snipe")
              (0x45uy, "Magic Sword")
              (0x46uy, "Sword Skill")
              (0x47uy, "All Magic")
              (0x48uy, "All Magic")
              (0x49uy, "Phantom")
              (0x4Auy, "All Swordskill")
              (0x4Buy, "Destroy Sword")
              (0x4Cuy, "Holy Magic")
              (0x67uy, "Fear")
              (0x68uy, "Warlock Summon")
              (0x6Buy, "Fear")
              (0x6Cuy, "Ja Magic")
              (0x6Fuy, "Fear")
              (0x70uy, "Dimension Magic")
              (0x73uy, "Fear")
              (0x74uy, "Impure")
              (0x77uy, "Fear")
              (0x78uy, "All Magic")
              (0x7Buy, "Ultimate Magic")
              (0x7Cuy, "Chaos")
              (0x7Duy, "Complete Magic")
              (0x7Euy, "Saturation")
              (0x9Buy, "Sword Skill")
              (0x9Cuy, "Charge")
              (0x9Duy, "Black Magic")
              (0x9Euy, "Time Magic")
              (0x9Fuy, "Yin-Yang Magic")
              (0xA0uy, "Summon Magic")
              (0xA1uy, "Item")
              (0xA2uy, "White Magic")
              (0xA3uy, "Black Magic")
              (0xA4uy, "Yin-Yang Magic")
              (0xAAuy, "Byblos")
              (0xABuy, "Work")
              (0xACuy, "Bio")
              (0xADuy, "Dark Cloud")
              (0xAEuy, "Dark Magic")
              (0xAFuy, "Night Magic") ]

    // Reaction, support and movement ability names (IDs 0x1A6 to 0x1FD): the same handbook, part 1 code tables.
    let private abilityNames : Map<uint16, string> =
        Map.ofList
            [ (0x1A6us, "A Save")
              (0x1A7us, "MA Save")
              (0x1A8us, "Speed Save")
              (0x1A9us, "Sunken State")
              (0x1AAus, "Caution")
              (0x1ABus, "Dragon Spirit")
              (0x1ACus, "Regenerator")
              (0x1ADus, "Brave Up")
              (0x1AEus, "Face Up")
              (0x1AFus, "MP Restore")
              (0x1B0us, "HP Restore")
              (0x1B1us, "Critical Quick")
              (0x1B2us, "Meatbone Slash")
              (0x1B3us, "Counter Magic")
              (0x1B4us, "Counter Tackle")
              (0x1B5us, "Counter Flood")
              (0x1B6us, "Absorb Used MP")
              (0x1B7us, "Gilgame Heart")
              (0x1B8us, "Reflect")
              (0x1B9us, "Auto Potion")
              (0x1BAus, "Counter")
              (0x1BBus, "(nothing)")
              (0x1BCus, "Distribute")
              (0x1BDus, "MP Switch")
              (0x1BEus, "Damage Split")
              (0x1BFus, "Weapon Guard")
              (0x1C0us, "Finger Guard")
              (0x1C1us, "Abandon")
              (0x1C2us, "Catch")
              (0x1C3us, "Blade Grasp")
              (0x1C4us, "Arrow Guard")
              (0x1C5us, "Hamedo")
              (0x1C6us, "Equip Armor")
              (0x1C7us, "Equip Shield")
              (0x1C8us, "Equip Sword")
              (0x1C9us, "Equip Katana")
              (0x1CAus, "Equip Crossbow")
              (0x1CBus, "Equip Spear")
              (0x1CCus, "Equip Axe")
              (0x1CDus, "Equip Gun")
              (0x1CEus, "Half of MP")
              (0x1CFus, "Gained JP-UP")
              (0x1D0us, "Gained EXP-UP")
              (0x1D1us, "Attack UP")
              (0x1D2us, "Defense UP")
              (0x1D3us, "Magic Att. UP")
              (0x1D4us, "Magic Def. UP")
              (0x1D5us, "Concentrate")
              (0x1D6us, "Train")
              (0x1D7us, "Secret Hunt")
              (0x1D8us, "Martial Arts")
              (0x1D9us, "Monster Talk")
              (0x1DAus, "Throw Item")
              (0x1DBus, "Maintenance")
              (0x1DCus, "Two Hands")
              (0x1DDus, "Two Swords")
              (0x1DEus, "Monster Skill")
              (0x1DFus, "Defend")
              (0x1E0us, "Equip Change")
              (0x1E1us, "(nothing)")
              (0x1E2us, "Short Charge")
              (0x1E3us, "Non-charge")
              (0x1E6us, "Move +1")
              (0x1E7us, "Move +2")
              (0x1E8us, "Move +3")
              (0x1E9us, "Jump +1")
              (0x1EAus, "Jump +2")
              (0x1EBus, "Jump +3")
              (0x1ECus, "Ignore Height")
              (0x1EDus, "Move-HP Up")
              (0x1EEus, "Move-MP Up")
              (0x1EFus, "Move-Get Exp")
              (0x1F0us, "Move-Get Jp")
              (0x1F1us, "Cannot enter water")
              (0x1F2us, "Teleport")
              (0x1F3us, "Teleport 2")
              (0x1F4us, "Any Weather")
              (0x1F5us, "Any Ground")
              (0x1F6us, "Move in Water")
              (0x1F7us, "Walk on Water")
              (0x1F8us, "Move on Lava")
              (0x1F9us, "Move Underwater")
              (0x1FAus, "Float")
              (0x1FBus, "Fly")
              (0x1FCus, "Silent Walk")
              (0x1FDus, "Move-Find Item") ]

    // ----- Public formatting functions -----

    /// <summary>Gets the display name for an FFT item ID.</summary>
    /// <param name="itemId">Item ID from save data or a shop/inventory table.</param>
    /// <returns>The item name, or an unknown-item placeholder if the ID is not in the table.</returns>
    [<CompiledName("GetItemName")>]
    let getItemName (itemId: byte) =
        lookup itemNames (sprintf "Unknown item 0x%02X" itemId) itemId

    /// <summary>Gets the display name for an FFT job or monster ID.</summary>
    /// <param name="jobId">Job ID from save data.</param>
    /// <returns>The job or monster name, or an unknown-job placeholder if the ID is not in the table.</returns>
    [<CompiledName("GetJobName")>]
    let getJobName (jobId: byte) =
        lookup jobNames (sprintf "Unknown job 0x%02X" jobId) jobId

    /// <summary>Gets the display name for a skillset (command set) ID, such as the secondary skillset of a unit.</summary>
    /// <param name="skillsetId">Skillset ID from save data (for example <c>UnitStats.SecondarySkillset</c>).</param>
    /// <returns>
    /// The skillset name, or an unknown-skillset placeholder if the ID is not in the table. Several IDs share a name,
    /// because story characters each have their own copy of a skillset. The source has no entry for IDs such as 0x4D
    /// (a Ramza skillset in the saves), which use the placeholder.
    /// </returns>
    /// <remarks>
    /// Names come from Aerostar's GameShark Handbook (<see href="https://www.m-l.org/~greerga/fftnet/fftmech/"/>).
    /// </remarks>
    [<CompiledName("GetSkillsetName")>]
    let getSkillsetName (skillsetId: byte) =
        match Map.tryFind skillsetId skillsetNames with
        | Some name -> name
        | None -> sprintf "Unknown skillset 0x%02X" skillsetId

    /// <summary>Gets the display name for a reaction, support or movement ability ID.</summary>
    /// <param name="abilityId">Ability ID from a unit's reaction, support or movement slot.</param>
    /// <returns>
    /// The ability name, or an unknown-ability placeholder. Only the IDs 0x1A6 to 0x1FD (reaction, support and
    /// movement abilities) are named; action abilities such as spells are not in the table.
    /// </returns>
    /// <remarks>
    /// Names come from Aerostar's GameShark Handbook (<see href="https://www.m-l.org/~greerga/fftnet/fftmech/"/>).
    /// </remarks>
    [<CompiledName("GetAbilityName")>]
    let getAbilityName (abilityId: uint16) =
        match Map.tryFind abilityId abilityNames with
        | Some name -> name
        | None -> sprintf "Unknown ability 0x%03X" abilityId

    /// <summary>Converts a parsed zodiac value into a user-facing string.</summary>
    /// <param name="zodiac">Parsed zodiac sign from <see cref="FinalFantasyTactics.ZodiacSign"/>.</param>
    /// <returns>A display name for the zodiac sign.</returns>
    [<CompiledName("GetZodiacName")>]
    let getZodiacName (zodiac: FinalFantasyTactics.ZodiacSign) =
        match zodiac with
        | FinalFantasyTactics.ZodiacSign.Aries -> "Aries"
        | FinalFantasyTactics.ZodiacSign.Taurus -> "Taurus"
        | FinalFantasyTactics.ZodiacSign.Gemini -> "Gemini"
        | FinalFantasyTactics.ZodiacSign.Cancer -> "Cancer"
        | FinalFantasyTactics.ZodiacSign.Leo -> "Leo"
        | FinalFantasyTactics.ZodiacSign.Virgo -> "Virgo"
        | FinalFantasyTactics.ZodiacSign.Libra -> "Libra"
        | FinalFantasyTactics.ZodiacSign.Scorpio -> "Scorpio"
        | FinalFantasyTactics.ZodiacSign.Sagittarius -> "Sagittarius"
        | FinalFantasyTactics.ZodiacSign.Capricorn -> "Capricorn"
        | FinalFantasyTactics.ZodiacSign.Aquarius -> "Aquarius"
        | FinalFantasyTactics.ZodiacSign.Pisces -> "Pisces"
        | FinalFantasyTactics.ZodiacSign.Serpentarius -> "Serpentarius"
        | FinalFantasyTactics.ZodiacSign.UnknownZodiac value -> sprintf "Unknown zodiac 0x%02X" value

    /// <summary>Gets a display name for a unit character-identity byte.</summary>
    /// <param name="identity">The raw character identity value from unit data.</param>
    /// <returns>
    /// A human-readable identity label. Special characters (0x01-0x49) use the game's sprite
    /// names; several story characters legitimately have more than one ID (one per incarnation),
    /// for example Mustadio 0x16/0x22 and Rafa 0x19/0x29. 0x80, 0x81 and 0x82 are the generic
    /// male, female and monster identities.
    /// </returns>
    [<CompiledName("GetCharacterIdentityName")>]
    let getCharacterIdentityName (identity: byte) =
        match identity with
        | 0x80uy -> "Male"
        | 0x81uy -> "Female"
        | 0x82uy -> "Monster"
        | _ ->
            match Map.tryFind identity specialCharacterNames with
            | Some name -> name
            | None -> sprintf "Character 0x%02X" identity

    /// <summary>Formats the save date for display.</summary>
    /// <param name="month">Save month byte (<c>SaveDate</c> item 1).</param>
    /// <param name="day">Save day byte (<c>SaveDate</c> item 2).</param>
    /// <returns>A simple <c>MM/DD</c> string.</returns>
    /// <remarks>
    /// From F# you can pass the tuple directly: <c>getSaveDateText fft.SaveDate</c>.
    /// From C# and VB.NET pass <c>fft.SaveDate.Item1, fft.SaveDate.Item2</c>.
    /// </remarks>
    [<CompiledName("GetSaveDateText")>]
    let getSaveDateText (month: byte, day: byte) = sprintf "%02u/%02u" month day

    /// <summary>Formats the raw game-time counter for display.</summary>
    /// <param name="gameTime">Game time value from save data.</param>
    /// <returns>The game time rendered as an unsigned decimal string.</returns>
    [<CompiledName("GetGameTimeText")>]
    let getGameTimeText (gameTime: uint32) = sprintf "%u" gameTime

    /// <summary>Formats the game-time counter, which is play time in seconds, as hours, minutes and seconds.</summary>
    /// <param name="gameTime">Game time value from save data.</param>
    /// <returns>
    /// <c>HH:MM:SS</c>. The hours are not wrapped, so a counter past 99 hours shows three or more digits
    /// (for example 212740 gives <c>59:05:40</c>).
    /// </returns>
    [<CompiledName("GetGameTimeClockText")>]
    let getGameTimeClockText (gameTime: uint32) =
        let total = uint64 gameTime
        sprintf "%02u:%02u:%02u" (total / 3600UL) ((total % 3600UL) / 60UL) (total % 60UL)

    /// <summary>Decodes the main-character name bytes (FFT text encoding) into a display string.</summary>
    /// <param name="nameBytes">Raw name bytes from <see cref="FinalFantasyTactics.FftSaveData.MainCharName"/>.</param>
    /// <returns>The decoded character name, up to the 0xFE end-of-string marker.</returns>
    [<CompiledName("GetMainCharacterName")>]
    let getMainCharacterName (nameBytes: byte[]) = decodeFftText nameBytes

    /// <summary>
    /// Encodes a main-character name into the 17-byte FFT text buffer used for save editing.
    /// </summary>
    /// <param name="name">
    /// Display name to encode. Letters, digits and space are supported;
    /// any other character is replaced by a space.
    /// </param>
    /// <returns>
    /// A 17-byte array: the name (at most 16 characters), a 0xFE terminator, then space padding.
    /// </returns>
    [<CompiledName("EncodeMainCharacterName")>]
    let encodeMainCharacterName (name: string) = encodeFftFixed 17 name

    /// <summary>Decodes a unit nickname byte array (FFT text encoding) into a display string.</summary>
    /// <param name="nicknameBytes">Raw nickname bytes from <see cref="FinalFantasyTactics.UnitStats.Nickname"/>.</param>
    /// <returns>The decoded nickname, up to the 0xFE end-of-string marker.</returns>
    [<CompiledName("GetUnitNickname")>]
    let getUnitNickname (nicknameBytes: byte[]) = decodeFftText nicknameBytes

    /// <summary>
    /// Encodes a unit nickname into the 16-byte FFT text buffer used for save editing.
    /// </summary>
    /// <param name="nickname">
    /// Nickname to encode. Letters, digits and space are supported; any other character
    /// is replaced by a space.
    /// </param>
    /// <returns>
    /// A 16-byte array: the nickname (at most 15 characters), a 0xFE terminator, then space padding.
    /// </returns>
    [<CompiledName("EncodeUnitNickname")>]
    let encodeUnitNickname (nickname: string) = encodeFftFixed 16 nickname

    /// <summary>Formats an item quantity for display.</summary>
    /// <param name="quantity">The raw quantity byte.</param>
    /// <returns>An empty string for zero, otherwise a quantity suffix like <c>x3</c>.</returns>
    [<CompiledName("FormatQuantity")>]
    let formatQuantity (quantity: byte) = quantityText quantity

    /// <summary>Formats an inventory or shop stack as <c>name quantity</c>.</summary>
    /// <param name="itemId">Item ID byte used as the lookup key.</param>
    /// <param name="quantity">Item quantity byte.</param>
    /// <returns>A display string combining the item name and quantity.</returns>
    [<CompiledName("FormatItemStack")>]
    let formatItemStack (itemId: byte) (quantity: byte) =
        let name = getItemName itemId
        let amount = quantityText quantity

        if String.IsNullOrEmpty amount then
            name
        else
            sprintf "%s %s" name amount

    /// <summary>Formats a player inventory entry for display.</summary>
    /// <param name="slotIndex">Inventory byte index, which corresponds to the item ID.</param>
    /// <param name="quantity">Item quantity byte.</param>
    /// <returns>A formatted inventory entry string.</returns>
    [<CompiledName("FormatInventoryItem")>]
    let formatInventoryItem (slotIndex: byte) (quantity: byte) = formatItemStack slotIndex quantity

    /// <summary>Formats a fur-shop inventory entry for display.</summary>
    /// <param name="slotIndex">Fur-shop byte index, which corresponds to the item ID.</param>
    /// <param name="quantity">Item quantity byte.</param>
    /// <returns>A formatted fur-shop entry string.</returns>
    [<CompiledName("FormatFurShopItem")>]
    let formatFurShopItem (slotIndex: byte) (quantity: byte) = formatItemStack slotIndex quantity

    /// <summary>Formats a raw job ID as a display label.</summary>
    /// <param name="jobId">Job ID byte from save data.</param>
    /// <returns>The job name for the supplied ID.</returns>
    [<CompiledName("FormatJobLabel")>]
    let formatJobLabel (jobId: byte) = getJobName jobId

    /// <summary>Builds a short summary string for a unit.</summary>
    /// <param name="unit">The parsed unit record.</param>
    /// <returns>A summary in the form <c>identity - job</c>.</returns>
    [<CompiledName("FormatUnitSummary")>]
    let formatUnitSummary (unit: FinalFantasyTactics.UnitStats) =
        let identity = getCharacterIdentityName unit.CharacterIdentity
        let job = getJobName unit.JobId
        sprintf "%s - %s" identity job
