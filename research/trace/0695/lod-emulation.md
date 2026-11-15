# updateBlockLOD run from the client exe: the server's port is byte-identical (OPEN-LEADS L264)

Written 2026-11-11. Question: does TerrainLod.UpdateBlockLod (the server's port of VoxelFarm::updateBlockLOD,
trace/0695/lod-qef.md, docs/terrain.md "Coarse levels") give the same coarse parent blocks as the client's own machine
code? The function never runs in the client (no caller, no vtable), so Frida cannot capture it. Here it was executed
from Landmark64.exe in the Unicorn CPU emulator (unicorn 2.1.4, approved by the user) on the same inputs as the server.

Marks: [P] proven by the run, [I] inferred. Addresses are 0.695. Harness: <scratch>\lodemu (README.md there).

## 1. Result

**Identical [P].** Every parent block the client's code wrote equals the server's, byte for byte: flags, u16
materials and the three offset bytes of every voxel. No 1-step offset (rounding) differences either.

| Input set | Parents | Parent voxels set | Differing voxels (flags / materials / offsets) |
|---|---|---|---|
| Unit-test cylinder cells (Tests/Data/TerrainLod, 8 level-2 cells) | 6 | 12,140 | 0 / 0 / 0 |
| Landscape 464, build layer, every level-3 parent | 39 | 91,693 | 0 / 0 / 0 |
| Landscape 464, level 4 from the level-3 copies | 13 | 14,896 | 0 / 0 / 0 |
| Landscape 391, stamps layer 0 (spread sample of 5,655) | 25 | 75,735 | 0 / 0 / 0 |
| Landscape 391, build layer (all) | 5 | 3,943 | 0 / 0 / 0 |
| Landscape 415, stamps layer 0 (spread sample of 5,207) | 25 | 144,273 | 0 / 0 / 0 |
| Landscape 460, build layer (all) | 21 | 32,028 | 0 / 0 / 0 |
| Synthetic stress parents (§3) | 24 | 1,061,734 | 0 / 0 / 0 |
| **Total** | **158** | **1,436,442** | **0 / 0 / 0** |

- Real data: copies of server-data/worlds/dev/TerrainEdits taken 2026-11-11 (landscape 464: 115 cells, all in the build
  layer; 465 has no edited cells; 416 and 419 were not run).
- The run is not sensitive to uninitialised memory on these inputs: with the stack and malloc memory filled with 0xCD
  instead of 0 the client's output is unchanged for the cylinder and 464 sets (§4 for the synthetic set).
- Positive control [P]: a synthetic parent with stored 0xFFFC (interior air, bit 0 set) differs in 19,497 materials,
  4,931 flags and 45,648 offsets, as it must: the server reads 0xFFFC as material 0 (TerrainLod.cs `Material`, the one
  deliberate [server] rule, line 690); VoxelFarm has no such rule. The server no longer stores 0xFFFC
  (TerrainEdits.RepairInteriorAir), and no real cell in the sets above had one. The harness does see differences.

## 2. Method

- **Exe.** <0.695 install>\Landmark64.exe, every section mapped at its virtual address (image base
  0x140000000, no relocation). Called as FUN_142aadbb0(pred, store, &parentId, 0, 0, 0, 39, 39, 39) with the Windows
  x64 convention (four register arguments, five on the stack, 0x20 home space), MXCSR 0x1F80, returning to a sentinel.
- **Call tree (static, calltree.py from .pdata + capstone).** The function reaches FUN_142a75720 (neighbour step),
  FUN_142aa7820 (quads), FUN_142aa9a00 / FUN_142aa9830 (thin test), FUN_142aa2900 .. FUN_142aa594d (QEF / SVD), the CRT
  malloc 0x1437eeef0, free 0x1437eee60, memset 0x1437ed6e0, memcpy 0x1437ecb60, __chkstk 0x1437ed680 and
  __security_check_cookie 0x1437f2bc0, plus the profiler scope (FUN_142bf5390 / FUN_142bf68b0 / FUN_142bf6990, atexit),
  which is skipped by setting its "initialised" bit DAT_145eb4ea4 and leaving the profiler globals DAT_145422ea1 and
  DAT_14540bf80 at their file value 0. None of the math code calls an import.
- **Stubs.** malloc / free / memset / memcpy: the entry byte is replaced by `ret` and the work is done in Python.
  __chkstk and the cookie check run natively (a fake TEB on GS gives StackLimit; the cookie global keeps its file value
  0x2B992DDFA232, so the check passes on its own). Every IAT slot points at a trap; reaching one, any code outside the
  call tree, the /GS failure path, an unmapped access or an unexpected vtable slot stops the run with an error. None
  happened in any run.
- **pred** is `mov al, 1; ret` (always true). **store** vtbl+0x18 is a hooked `ret`: the parent id with create = 1
  gets a zeroed 384,000-byte block (fetched once per call), every other id gets the input cell or null. The store was
  never asked for a create on another id, never asked for a cell outside the server's 4 x 4 x 4 grid (2P − 1 .. 2P + 2
  per axis, TerrainLod.Grid), and for parents at coordinate 0 it was asked for id 0: the neighbour step's invalid id
  DAT_145eb4710 is a .bss global no code writes (ripscan.py finds reads only), so at run time it is 0, a level-0 id no
  store holds. The port's "no block" for it is right.
- **Server side.** A throwaway console tool (<scratch>\lodemu\srv) built from a `git archive` of LandmarkEmu HEAD
  3978b95b (client-0.695; working tree clean), assembly named LandmarkEmulator.Tests so the existing InternalsVisibleTo
  reaches TerrainLod.Grid and TerrainLod.UpdateBlockLod. It reads cells exactly as the server's refresh does
  (TerrainEdits.Load on a copy of the folder, TerrainEdits.CopyCell, BlockData.KeepVertexOnly = true; level 4 from the
  level-3 outputs, empty copies read as missing) and runs pred = true over the whole cell with a fresh Scratch. It
  writes each parent's grid cells in the client's block layout, which the emulator loads as its store.
- **Compare.** compare.py: per voxel, flags, materials and the three offset bytes; offset differences are split into
  1-step and larger.

## 3. What the inputs exercised [P, counters at points in FUN_142aadbb0]

| | real sets | synthetic |
|---|---|---|
| child cubes with bit 1 (FUN_142aa7820 calls) / with quads | 2,039,046 / 564,452 | 3,249,872 / 2,721,297 |
| thin tests / thin (a candidate) | 352,032 / 8,940 | 695,551 / 474,725 |
| parent voxels with triangles / 64 or more (no solve) | 144,298 / 3,054 | 704,079 / 143,341 |
| QEF first solves / corner re-solves | 141,244 / 9,300 | 560,738 / 112,562 |
| 2-row QEFs (one quad, the U[2][2] read) | 0 | 73 |
| consistency-check / neighbour-write cell lookups (through the store) | 3,071 / 604 | 82,626 / 9,141 |

The synthetic parents (srv `synth`, seed 1): eight random-noise grids (solid density 2-98 %, vertex bits 5-90 %,
1-6 materials, explicit material-0 voxels, random offset bytes 0-255), two with 40 % of the grid cells missing, four
smooth shapes (sphere, wavy ground, box, cylinder) with jittered offsets, six sets of 1-voxel plates along x, y and z on
child-cell borders (grid voxels 40/41/79/80) and inside, with 1-voxel rods and vertex bits in the air beside them, and
four parents at x, y or z = 0 (the invalid-id path).

**Code coverage [P]** (TRACE=1 runs over all real sets, the cylinder and 16 of the synthetic parents; coverage.py,
branch sides counted where the branch itself ran; <scratch>\lodemu\coverage.txt):

| Function | Instructions run | Branch sides run |
|---|---|---|
| updateBlockLOD FUN_142aadbb0 | 1,595 of 1,690 | 286 of 308 |
| quads FUN_142aa7820 | all 440 | 75 of 76 |
| thin test FUN_142aa9a00 / FUN_142aa9830 | all | 20 of 20 / 28 of 28 |
| neighbour step FUN_142a75720 | all 146 | 24 of 24 |
| QEF / SVD FUN_142aa2900 .. FUN_142aa594d | 2,687 of 2,935 | 375 of 388 |

The 22 sides not run in FUN_142aadbb0 are: the profiler (5: static init and the scope begin / end, disabled as in
the game), the predicate-false paths (4: the written mask; pred = true here and in the server), the last-fetched-id
cache hit (1: never with the whole-cell box, each octant's child id differs), and range clamps the values never hit
(12 [I from the asm]: one in the corner re-solve's [−1, 2] clamp and the quantiser's clamps in the neighbour writes,
whose inputs are always in [0, 1]). The 13 in the SVD are numerical special cases inside its QR / Givens steps; the one
in FUN_142aa7820 is an arm of its small cache of recently fetched neighbour cells (which cache slot a lookup hits, not
a result). Apart from the predicate-false paths, which belong to the open "live's predicate" question, no side the
server's inputs can reach went unchecked.

## 4. What it settles and what it does not

- **Settled [P]: the port is the client's rule, bit for bit,** including the SVD's operation order (no FMA; Unicorn's
  softfloat SSE is correctly rounded, and the code uses only IEEE-exact SSE/SSE2 operations: no rcpss / rsqrtss, no
  x87), the thin test, the consistency check, the neighbour writes on thin features, the corner re-solve, the ≥ 64
  triangle fallback, missing neighbour cells and the invalid id at coordinate 0. The "neighbour writes on thin plates"
  item of L264 is the client's own behaviour, not a port artefact.
- **The 2-row QEF's uninitialised read is harmless [P].** The 73 one-quad solves in the synthetic set read U[2][2]
  from a buffer the call never writes (lod-qef.md §5). Filling the stack and malloc memory with 0xCD instead of 0 gives
  the same 1,061,734 voxels, so the value read there does not reach the output on these inputs; the port's zeroing
  (Scratch.BeginParent) matches a zeroed stack and the 0xCD one alike. Real cells had no one-quad solve at all.
- **Not settled (server-side behaviour of live, not in the exe):** live's predicate and box (a full rebuild with
  pred = true is assumed; an incremental dirty-predicate update can give other bytes through the written mask and the
  old parent contents), and which store live passed for unedited neighbour cells (missing vs empty blocks). The port
  matches the client for whatever store it is given; these remain open under L264.
- **No server change** follows from this run. VoxelFarmQef.cs / TerrainLod.cs need no fix.

## 5. Files

- Harness (scratch, not in the repo): <scratch>\lodemu: README.md, emu.py (Unicorn runner), compare.py,
  coverage.py, calltree.py, ripscan.py, srv\ (server tool), src\ (HEAD export), cases\ (inputs and outputs, large),
  run_*.log.
- Server code checked: LandmarkEmu/LandmarkEmulator.EnvServer.Core/Terrain/TerrainLod.cs (UpdateBlockLod :776,
  BuildVoxel :804, CubeTriangles :954, Thick :1053, Consistent :1085, WriteNeighbours :1117, SolveVertex :1163,
  Scratch.BeginParent :662) and VoxelFarmQef.cs (Solve :63).
