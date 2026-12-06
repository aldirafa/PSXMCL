# Memory Card Format

How PSXMCL reads a PlayStation memory card image. Everything here is implemented in [`MemoryCard.fs`](https://github.com/aldirafa/PSXMCL/blob/main/MemoryCard.fs).

![Memory card layout: 16 blocks of 8 KB, block 0 is the directory, an FFT save fills one block of 64 frames](https://raw.githubusercontent.com/aldirafa/PSXMCL/main/assets/readme/card-layout.svg)

## Sizes

| Unit | Size | Count |
| --- | --- | --- |
| Card | 131 072 bytes (128 KB) | 1 |
| Block | 8 192 bytes (8 KB) | 16 per card |
| Frame | 128 bytes | 64 per block |

The constants are `MemoryCard.TotalSize`, `BlockSize`, `FrameSize`, `BlockCount` and `FramesPerBlock`. `readFromBytes` rejects any input that is not exactly `TotalSize` bytes.

## Block 0: header, directory, broken sectors

| Frames | Content | PSXMCL |
| --- | --- | --- |
| 0 | Header frame, starts with the ASCII bytes `MC`. | `HeaderValid` |
| 1 to 15 | Directory: one entry for each of blocks 1 to 15. | `Directory` (15 entries) |
| 16 to 35 | Broken-sector list. | `BrokenSectors` (20 entries) |

Every one of these frames ends with a checksum byte: the XOR of the first 127 bytes. `HeaderValid` requires both the `MC` marker and a correct checksum. Each directory entry and broken-sector entry carries its own `IsValid` flag.

### Directory entry

| Offset | Size | Field | Meaning |
| --- | --- | --- | --- |
| 0x00 | 4 | `State` | Allocation state (below). |
| 0x04 | 4 | `FileSize` | File size in bytes, little endian. |
| 0x08 | 2 | `NextBlock` | Next block of the file, or `0xFFFF` for the last one. |
| 0x0A | 21 | `FileName` | ASCII, zero terminated. |
| 0x7F | 1 | checksum | XOR of bytes 0x00 to 0x7E. |

| Value | `BlockAllocationState` | Meaning |
| --- | --- | --- |
| `0x51` | `InUseFirst` | First or only block of a file |
| `0x52` | `InUseMiddle` | Middle block |
| `0x53` | `InUseLast` | Last block |
| `0xA0` | `FreeFormatted` | Free, freshly formatted |
| `0xA1` to `0xA3` | `FreeDeletedFirst` / `Middle` / `Last` | Deleted, may hold leftover data |
| anything else | `Unknown` | Corrupt or non-standard |

Only `InUseFirst` starts a file, so `card.Files` has one entry per `InUseFirst` block.

### Following a file across blocks

`NextBlock` is a zero-based directory index, so a value of `n` points at block `n + 1`. PSXMCL follows the chain and exposes the 1-based block numbers as `SaveFile.BlockIndices`. The walk stops at `0xFFFF`, at a link outside the directory, or when a block repeats, so a damaged card never throws while reading.

## Inside a file's first block

| Frame | Content |
| --- | --- |
| 0 | Title frame, starts with ASCII `SC` |
| 1 to *k* | Icon frames, where *k* is 1, 2 or 3 |
| *k* + 1 to 63 | Save data |

A title frame holds:

| Offset | Size | Field |
| --- | --- | --- |
| 0x02 | 1 | Icon display flag: `0x11` static (1 frame), `0x12` two frames, `0x13` three frames |
| 0x03 | 1 | Block number |
| 0x04 | 64 | Title, Shift-JIS, zero terminated |
| 0x60 | 32 | Icon palette: 16 colours, 2 bytes each |

Blocks after the first hold nothing but data.

PSXMCL decodes Shift-JIS through code page 932. .NET does not register that code page by default, so the library registers `CodePagesEncodingProvider` itself the first time it reads a title. You do not need to do anything.

## SaveFile

`SaveFile.Data` is the file's payload, with the title and icon frames removed:

```text
Data length = (63 - iconFrames) * 128 + (blockCount - 1) * 8192
```

An FFT save with one icon frame is one block, so `Data` is 62 × 128 = **7 936 bytes**.

## Writing back

`MemoryCard.withFileData` is the only way PSXMCL changes a card. It checks that:

1. every block index is between 1 and 15;
2. the first block belongs to a file that is already on the card;
3. `Data` has exactly the length above.

If a check fails it throws `ArgumentException` and the card is untouched. Otherwise it copies the raw card, writes the data frames back into place and returns a new `MemoryCard`. The title frame, icons and directory are carried over unchanged. `write` and `writeToBytes` then output the raw bytes.

PSXMCL does not create, delete or move files.
