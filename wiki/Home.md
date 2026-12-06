![PSXMCL](https://raw.githubusercontent.com/aldirafa/PSXMCL/main/assets/readme/hero.svg)

**PSXMCL** is a .NET library that reads, edits and writes PlayStation memory card images, and understands the Final Fantasy Tactics save stored on them. It works from F#, C# and Visual Basic .NET.

## Where to start

| I want to... | Go to |
| --- | --- |
| Install the package and read my first save | [Getting Started](Getting-Started) |
| Copy a recipe for a common edit | [Cookbook](Cookbook) |
| Understand how a memory card is laid out | [Memory Card Format](Memory-Card-Format) |
| Know which byte of the FFT save is what | [FFT Save Format](FFT-Save-Format) |
| Fix something that behaves oddly | [FAQ](FAQ) |
| Build, test or release the library | [Contributing and Releases](Contributing-and-Releases) |

## The four modules

| Module | Job |
| --- | --- |
| `MemoryCard` | 128 KB card images: directory, title and icon frames, file data. |
| `FinalFantasyTactics` | The FFT save block as typed records, plus `With...` edit helpers. |
| `FinalFantasyTacticsEnums` | Typed palettes, gender flags, equipment and ability slots. |
| `FinalFantasyTacticsStrings` | Names, display text and FFT's own text encoding. |

The step-by-step scenarios are in [USAGE.md](https://github.com/aldirafa/PSXMCL/blob/main/USAGE.md). This wiki holds the reference material and recipes.

> The wiki is generated from the `wiki/` folder in the repository. Edit it there with a pull request. Changes made in the GitHub wiki editor are overwritten on the next sync.
