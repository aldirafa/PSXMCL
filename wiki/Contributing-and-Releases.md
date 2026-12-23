# Contributing and Releases

## Repository layout

| Path | What is there |
| --- | --- |
| `MemoryCard.fs` | Memory card I/O |
| `FinalFantasyTactics.fs` | FFT save model and `With...` helpers |
| `FinalFantasyTactics.Enums.fs` | Typed enums and slot helpers |
| `FinalFantasyTactics.Strings.fs` | Names, text encoding, display helpers |
| `FinalFantasyTactics.Mechanics.fs` | Battle-mechanics formulas and the class and equipment lookups |
| `FinalFantasyTactics.MechanicsData.fs` | Generated tables from the Battle Mechanics Guide. Do not edit by hand |
| `tools/generate_bmg_data.py` | Rebuilds `FinalFantasyTactics.MechanicsData.fs` from the guide |
| `PSXMCL.fsproj` | The package, including its `<Version>` |
| `tests/PSXMCL.Tests` | xUnit tests, using `Final Fantasy Tactics_1.mcd` as a sample |
| `assets/readme` | SVG art used by the wiki, plus PNG renders of the README images (nuget.org does not show SVG) |
| `wiki/` | Source of this wiki |
| `.github/workflows` | CI, NuGet publishing, wiki sync |

The files compile in the order listed in `PSXMCL.fsproj`, so a module can only use the ones above it.

## Build and test

```bash
dotnet build PSXMCL.fsproj --configuration Release
dotnet test tests/PSXMCL.Tests --configuration Release
```

CI runs the same two commands on every push to `main` and on pull requests. Please keep the build free of warnings.

## Conventions

- Public functions carry `[<CompiledName("PascalCase")>]` so C# and VB see idiomatic names.
- Edits return a copy. Do not mutate the arrays inside a record.
- Anything an edit does not model must survive a round trip. Add a test when you touch serialisation.
- Public members have XML documentation. It ships with the package.
- Docs showing C# or VB should compile against the built DLL. Check them before you submit.

## Adding data

Identity names live in `specialCharacterNames` in `FinalFantasyTactics.Strings.fs`. When you add or correct a name, say where it comes from (FFHacktics wiki, GameShark handbook, your own save).

## Regenerating the mechanics tables

The class and equipment tables are transcribed from the [FFT Battle Mechanics Guide](https://www.m-l.org/~greerga/fftnet/fftmech/) by Aerostar. To rebuild them, download the guide's text file and run:

```bash
python3 tools/generate_bmg_data.py fftmech65.txt > FinalFantasyTactics.MechanicsData.fs
```

The script stops with a message if a class entry does not parse. The guide is not stored in the repository; keep Aerostar's credit in the README and in the file header when you change anything here.

## Docs and the wiki

The wiki is not edited in the browser. Its source is the `wiki/` folder, and the workflow `wiki-sync.yml` copies that folder to the GitHub wiki whenever a change to `wiki/` reaches `main`. Anything typed into the wiki editor is overwritten by the next sync.

- Page names are file names: `Memory-Card-Format.md` becomes "Memory Card Format".
- `_Sidebar.md` is the navigation. Add new pages there.
- Images come from `assets/readme` through `raw.githubusercontent.com` URLs.
- The README shows `hero.png` and `workflow.png` because nuget.org does not render SVG. When you change `hero.svg` or `workflow.svg`, render the PNG again at twice the size (2400 px wide).

**One-time setup.** GitHub creates the wiki repository only when its first page exists. In the repository, open **Settings**, make sure **Wiki** is enabled, then open the **Wiki** tab and choose **Create the first page**, and save any text. After that, run **Actions > Sync wiki > Run workflow** once. The workflow fails with a clear message if the wiki does not exist yet.

## Releasing

1. Change `<Version>` in `PSXMCL.fsproj` (for example `0.2.1`).
2. Open a pull request and merge it into `main` once CI is green.
3. Create a GitHub release with a new tag `v` plus the version (`v0.2.1`), targeting `main`. Pushing a `v*` tag is what starts publishing.

The `Publish to NuGet` workflow then:

1. stops if the tag does not match `<Version>`;
2. builds and runs the tests;
3. packs the library;
4. logs in to NuGet with a short-lived key (trusted publishing, no stored secret);
5. pushes the `.nupkg`, skipping a version that already exists.

If the NuGet login step fails, check the trusted-publishing policy on nuget.org: it must name this repository and the workflow file `publish.yml`.

A published version cannot be replaced. Fix the problem, bump the version and release again.
