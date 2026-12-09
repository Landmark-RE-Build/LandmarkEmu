# Pioneer lands' ground height: it is the same sampler (0.695)

2026-12-06, from the live Ghidra project `Landmark64.exe` (0.695 RVAs). Answers `PROMPT-ghidra-pioneer-height.md`
(emu repo, OPEN-LEADS L265). Research only: no exe, `tools/terrain/*` or server change.
Marks: **[P]** read in decompile / disassembly / data; **[I]** inferred; **[L]** needs a live Frida observation.

## 0. Verdict

**There is no separate Pioneer ground function.** A Pioneer land (continent 440-444) is built by the same class and
vtable slot as the classic islands: `VoxelFarm::ContinentMapHeightmapTerrain` vtable `0x1449b06b0` **+0x58** =
`FUN_144087ab0` [P code path; I that live's Pioneer data selects it; L to see it fire]. "Pioneer ground is not built by
the sampler the bake hooks" (pioneer-veins.md section 2, MODLOG 2026-10-17) is **not supported by the client code**.

Likely reason the earlier attempt saw no sampler: the hook tests the hit pointer `p6` with `readU8()`, but `p6` is an
8-byte **pointer** (`CBiome*`). A pointer with a zero low byte reads as "miss" [I strong, L]. Fix: `readU64() != 0`.
The existing hook should then bake 464-468 with no new address.

> **Live result 2026-12-06 (AgentShare `FridaAnswers1800.md`, `PioneerTerrainFlatness.md`):** the sampler fires on zone
> 464 (628 / 628 calls, vtable `0x1449b06b0`, `ContinentId` 440, `UseContinentMap` 1, `UseHeightLayerMap` 1,
> `ProceduralLayerType` 1). The plateau is median 1029.5 m, p5-p99 1027.5-1035.3 m, max 1037.4 m; a ramp falls to an ocean
> floor at about 741 m; no sample is below the surface-cache floor. The 628 `outBiome` pointers all had a non-zero low
> byte, so the `readU8` theory is not shown by that sample (other biomes untested), but `readU64() != 0` is still the
> right test. **Anchor fix:** the vtable is RVA `0x49b06b0` (VA `0x1449b06b0`); the `0x9b06b0` / `0x9b0620` below are
> typos for `0x49b06b0` / `0x49b0620`. Open: `FUN_144092f50` (base height + noise), lands 441-444, other biomes.

## 1. Summary table

| ID | What | VA | Prologue (16 B) | Notes |
|---|---|---|---|---|
| P1 | `ContinentMapHeightmapTerrain` vtable +0x58 = `FUN_144087ab0` (renamed `ContinentMapHeightmapTerrain_SampleHeight`) | `0x144087ab0` (RVA `0x4087ab0`) | `48 8b c4 55 53 56 57 41 54 41 55 41 56 41 57 48` | same as classic bake [P] |
| P1b | Fallback if `UseContinentMap == 0`: `CHeightmapTerrain` vtable `0x1449b0620` +0x58 = `FUN_142b0b6d0` | `0x142b0b6d0` (RVA `0x2b0b6d0`) | `f2 0f 11 5c 24 20 f2 0f 11 54 24 18 f2 0f 11 4c` | same argument list [P]; not expected for Pioneer |
| P2a | Caller, worker threads: `getContourDataRegular` (vtable +0x68) | `0x1440873e0` | `40 55 56 57 41 54 41 55 41 56 41 57 48 8d ac 24` | `(*vt+0x58)` in decompile [P] |
| P2b | Caller: `getContourDataAdaptive` (vtable +0x70) | `0x144086d30` | | `(*vt+0x58)` in decompile [P] |
| P2c | Caller: VeinProvider grid sampler (lod 2, limit DBL_MAX) | `0x143fd91b0` | `4c 8b dc 53 57 48 81 ec 28 01 00 00 41 0f 29 7b` | [P] |
| P2d | Caller: VeinProvider surface start | `0x143fdc6a0` | `40 55 56 41 54 41 56 41 57 48 81 ec 30 01 00 00` | [P] |
| P3 | Terrain object = `VoxelFarmCore+0x4e58` (qword idx `0x9cb`), result of core vtable +0x50 = `FUN_143ff6670` -> ctor `FUN_144082ff0`; `FUN_143fdce70` stores it at `VeinProvider+0x38`. Generator `ContinentMapHeightmap` (ctor `FUN_1440230d0`) at core `+0x4e48`, `VeinProvider+0x30`, `terrain+0x30` | Init `0x143ff9e30` | | no global; reach by hooking P1 |

## 2. Why it is the same class

`VoxelFarmCore::Init` (`FUN_143ff9e30`, only caller: core ctor `FUN_143fee1e0`) picks the terrain from the continent
definition copied to `core+0x5218`. Offsets match the emu's `ContinentDefinition`: `UseContinentMap` `+0x88` =
`core+0x52a0`, `ProceduralLayerType` `+0x158` = `core+0x5370` [P; loader `FUN_143cdf940` reads both keys].

| Test (in order) | Terrain built | `+0x58` |
|---|---|---|
| `ProceduralLayerType == 2` | `TerrainMeshLayer` (`FUN_144088210`): mesh layer, not a heightmap | n/a |
| else `UseContinentMap == 0` | `CHeightmap` + `CHeightmapTerrain` (`FUN_142b07fb0`) | `FUN_142b0b6d0` |
| else | `ContinentMapHeightmap` (`FUN_1440230d0`) + core virtual +0x50 = `FUN_143ff6670` -> `ContinentMapHeightmapTerrain` (`FUN_144082ff0`) | **`FUN_144087ab0`** |

Pioneer is the third row:

1. `FUN_143ff3fc0` uses the same `core+0x5370 == 2` gate to pick `TerrainMeshSurfaceCache%d.csc` vs
   `ContinentSurfaceCache%d.csc` [P]. This install has 215 `ContinentSurfaceCache*.csc` (incl. 440-444) and no
   `TerrainMeshSurfaceCache*`: no shipped land is a mesh layer.
2. The server clones the 406 capture's continent block and swaps only ids, offset / extents and bitmap names
   (`Landscapes.ZoneDetails`), so `UseContinentMap` true, `UseHeightLayerMap` true, `ProceduralLayerType` 1 [P].
   Continent_Shape_440 has the same format as 406 (BMP 1250 x 1250, 32 bpp) [P].
3. Even with `UseContinentMap == 0` the terrain would be a plain heightmap (P1b). There is no procedural height
   function behind `Continent_Shape`; the maps are read inside P1 by `FUN_144085670` / `FUN_144092f50` [P].

## 3. Signature and frame (B)

Prologue disassembly confirms x64: `RCX` this, `XMM1` x, `XMM2` z, `XMM3` scale, stack from `entry_rsp+0x28`:
outNormal, outBiome, outSurfaceMat, outMat2, lod, limit. Same as the hook's `sig` [P].

```
double ContinentMapHeightmapTerrain_SampleHeight(void* this, double x, double z, double scale,
    float* outNormal /*3 floats*/, void** outBiome /*8 bytes*/, int* outSurfaceMat, int* outMat2,
    int lod, double limit);
```

| Item | Value |
|---|---|
| Return | ground `y` in global dm; `0.0` on miss [P] |
| `outBiome` (hook `p6`) | **8-byte `CBiome*`**, `0` = miss, zeroed on entry [P]. Test `readU64() != 0` |
| `outSurfaceMat` (`p7`) | u32; `6` if the cell has no layer, else dominant layer's id [P] |
| `outMat2` (`p8`) | u32, written only when `> 0` [P] |
| `outNormal` (`p5`) | 12 bytes; the hook's 0x400 buffer is enough [P] |
| `x`, `z` | global dm. StaticZoneData 464-468: offset (2558400, 2000, 2556450) m, extents (8000, 4000, 8000) m, same as 391-417 [P]. So `OX=25584000`, `OZ=25564500`, `OY=20000`, 4000 x 4000 at 20 dm: unchanged |
| `scale`, `lod` | footprint `(1<<lod)*scale*0.025`. Client's VeinProvider queries use `lod=2`, `limit=DBL_MAX`, `scale=VeinProvider+0x10` [P]; the hook's `40 / 2` has the same shape [I it equals the mesher's ground; see check 1] |
| `limit` | `DBL_MAX` makes it read the default `*(double*)(hm+0x158)`, `hm = *(this+0x30)` [P]; the client passes `DBL_MAX` too |

## 4. Excerpts

```
double ContinentMapHeightmapTerrain_SampleHeight(void *this,double x,double z,double scale,
        float *outNormal,void **outBiome,int *outSurfaceMat,int *outMat2,int lod,double limit)
{
  *outBiome = 0; *outSurfaceMat = 0; *outMat2 = 0;
  footprint = (double)(1 << (lod & 31)) * scale * 0.025;
  if (limit == DBL_MAX) limit = *(double *)(FUN_144024620(*(this+0x30)) + 0x138);
  if (FUN_144085670(this,scale,lod,x) == 0) return 0.0;   /* biome-influence list */
  FUN_144092f50(local_348,x,limit,z);                      /* column search */
  *outBiome = local_2b8[0];                                /* CBiome*, dominant biome */
  if (local_2b8[0] == 0) return 0.0;
  ...                                                      /* normal, height-layer detail */
  return local_328 + detail;                               /* ground y */
}
```

Prologue use (`0x144087b1c..0x144087b5a`): `XMM9=XMM3`, `XMM11=XMM2`, `XMM12=XMM1`, `RSI=RCX`, `R13=[RBP+0x2c0]`
outNormal, `RDI=[RBP+0x2c8]` outBiome, `R15`/`R12` the material outs, `R14D=[RBP+0x2e0]` lod, then
`MOV qword ptr [RDI],0` (8-byte write), `MOV dword ptr [R15],0`, `MOV dword ptr [R12],0`.

Mesher caller `getContourDataRegular` (worker threads):

```
dVar25 = (double)(**(code **)(*local_1068 + 0x58))(local_1068, dVar27, dVar30, SUB84(param_3,0));
if (local_1070 == 0) { local_10b4 = 0x2c; *local_10a0 = '\x01'; break; }   /* no hit */
puVar26 = (undefined *)((dVar25 - dVar29) + dVar6);                          /* height for the column */
```

VeinProvider query (same shape as the hook):

```
local_110 = 0x7fefffffffffffff;  local_118 = 2;     /* limit DBL_MAX, lod 2 */
dVar10 = (*(*(VeinProvider+0x38) + 0x58))(VeinProvider+0x38, normal, x, z, VeinProvider+0x10, ...);
```

## 5. Interception plan (C)

1. **Same trick works.** P1 runs on terrain worker threads via P2a / P2b whenever the client generates a Pioneer cell's
   ground, and on the vein thread via P2c / P2d [P]. The existing `Interceptor.replace(FUN_144087ab0)` needs no new
   address.
2. **Fix the hit test [I strong].** Replace `p6.readU8()` with `!p6.readPointer().isNull()` (or `readU64() != 0`).
   `*outBiome` is a `CBiome*` from the table at `this+0x38` (node key `+0x70`, next `+0x78`: individually linked
   nodes), so about 1 in 16 such pointers has a zero low byte. Every biome with such a pointer turns the area it
   dominates into `NaN`. The Pioneer plateau has four biomes (440: 49 Tropical, 54 Ocean, 71 Plain, 74 Path); one
   unlucky node makes the plateau `NaN`, which looks like "the sampler does not build Pioneer ground" [L: count NaN in
   an old bake].
3. **Guard the continent.** On each native call check `*(this) == module.base + 0x9b06b0` and the u32 at
   `*(this+0x30) + 0x28` (definition `ContinentId`) is 440..444, so a stale terrain object from the previous landscape
   is never sampled after `start()` [I].
4. **If no call arrives** after a dev travel to 464 (0 hits in 30 s), also replace P1b (same signature) and log
   `this`'s first qword: `module+0x9b0620` means the `UseContinentMap == 0` branch. Not expected.
5. **Thread safety.** P1 keeps scratch on its own stack (0x358 frame + 4 x 0x78 records); the only shared writes are
   first-use static constants (`DAT_14560f2d8..14560f300`, fixed values) [P]. No lock or thread-local buffer in P1.
   It needs 12 / 8 / 4 / 4 bytes for the outs; the hook's buffers satisfy that. Calling inside the native call on a
   worker thread is what the classic bake does; a foreign thread is untested [L].

## 6. Validation (D)

1. **Replay check (strongest).** In the callback compare the native return of each real call `(x, z, scale, lod)` with
   `orig(t, x, z, 40, p5, p6, p7, p8, 2, DBL_MAX)` at the same `x, z`. Near-zero max / p99 on 464 = the hook's
   `40 / 2` is the drawn ground; a systematic offset = use the mesher's `scale` / `lod` [L].
2. **Surface cache.** Every sample >= `SurfaceCache.FloorAt` and inside the cache band: plateau between 1024 and 1040 m
   on 440-444 (pioneer-veins.md section 3).
3. **Measured points on 464 (local m):** feet 1027.90 at (140.0, -309.8); 1027.42 around (127-129, 170-176);
   1029.3-1029.5 near the Spire; grass pick hits 1027.82-1027.95 [P, measured 2026-11-01]. Expect the bake within about
   0.4 m (2 m grid error, p99 0.38 m on 406).
4. **NaN census.** NaN patches on the plateau (before the fix) or a mean of exactly 1029.0 (cell floor + 5 m) means the
   old estimate leaked in.

## 7. Written to Ghidra (saved)

Renamed `FUN_144087ab0` -> `ContinentMapHeightmapTerrain_SampleHeight` (prototype, plate comment),
`FUN_142b0b6d0` -> `CHeightmapTerrain_SampleHeight`, `FUN_143ff6670` -> `VoxelFarmCore_CreateContinentMapHeightmapTerrain`,
`FUN_144082ff0` -> `ContinentMapHeightmapTerrain_ctor`, `FUN_1440230d0` -> `ContinentMapHeightmap_ctor`,
`FUN_142b07fb0` -> `CHeightmapTerrain_ctor`, `FUN_142b06fa0` -> `CHeightmap_ctor`, `FUN_144088210` -> `TerrainMeshLayer_ctor`,
`FUN_143ff9e30` -> `VoxelFarmCore_InitTerrainLayers`, `FUN_143ff3fc0` -> `VoxelFarmCore_QueueSurfaceCacheLoad`,
`FUN_143fee1e0` -> `VoxelFarmCore_ctor`.

## 8. Open items

- **[L] No live sample.** Ticket: `FridaQuestions1800.md`.
- MODLOG 2026-10-17 (the source of "not that sampler") was not found in the emu checkout; I could not see what was
  observed. "Hook never fired" -> section 5 step 4 and the ticket decide it; "NaN / zero hits" -> step 2.
- `re/decomp_all_695` is not on this machine; all findings come from the open Ghidra project.
- `hm+0x158` (default `limit`, definition `+0x138`) is unnamed in `ContinentDefinition.cs`; probably a height cap [I].
- `ProceduralLayerType` values other than 1 and 2 were not enumerated.
- The sampler is the generated base only; dig / stamp layers on top are not in it [P].
