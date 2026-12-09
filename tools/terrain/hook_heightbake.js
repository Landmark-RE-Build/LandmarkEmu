// Read-only bake: sample the client's own heightmap terrain function (FUN_143fc3e00, ContinentMapHeightmapTerrain
// vtable +0x58) on a regular grid and stream heights + surface material ids to the runner. Samples are taken inside
// the sampler's own calls (on the terrain worker threads), a chunk at a time, so it never runs on a foreign thread.
// The Pioneer lands (continents 440-444) use this same sampler and the same 4000 x 4000 / 2 m frame (live-confirmed
// 2026-12-06, trace/0695/pioneer-height-sampler.md); bake them with bake_all.py like any island.
const mod = Process.getModuleByName("Landmark64.exe");
const rva = a => mod.base.add(ptr(a).sub(ptr("0x140000000")));
// Sampler addresses: 0.589 FUN_143fc3e00, 0.695 FUN_144087ab0 (same code, trace/0695/functions.tsv). Pick by prologue,
// not PE stamp — later 0.695 builds keep the same RVA (e.g. stamp 0x58a38fa2, 2017-02-14) but are not the Jan stamp
// the old check hard-coded (0x586d8017), which aborted before rpc.exports and made bake_all look like "no start".
const stamp = mod.base.add(mod.base.add(0x3c).readU32() + 8).readU32();
const PROLOGUE = "48 8b c4 55 53 56 57 41 54 41 55 41 56 41 57 48";
function prologueAt(abs) {
  return Array.from(new Uint8Array(rva(abs).readByteArray(16)))
    .map(b => b.toString(16).padStart(2, "0")).join(" ");
}
const samplerAbs = ["0x144087ab0", "0x143fc3e00"].find(a => prologueAt(a) === PROLOGUE);
if (!samplerAbs)
  throw new Error("heightbake: unknown client build (stamp 0x" + stamp.toString(16) + "), sampler not found");
const target = rva(samplerAbs);
const sig = ['pointer', 'double', 'double', 'double', 'pointer', 'pointer', 'pointer', 'pointer', 'int', 'double'];
const orig = new NativeFunction(target, 'double', sig);
const OX = 25584000, OZ = 25564500, OY = 20000;
const STEP = 20;            // dm (2 m)
const N = 4000;             // samples per side, centred on the zone origin
const ROWS_PER_CHUNK = 2;
const p5 = Memory.alloc(0x400), p6 = Memory.alloc(16), p7 = Memory.alloc(16), p8 = Memory.alloc(16);
let row = N, busy = false, started = Date.now();   // idle until start()
// The continent the grid must come from (start(continent); 0 = no check). The sampler's `this` +0x30 is the
// continent definition, whose u32 at +0x28 is ContinentId (read live on 440, trace/0695/pioneer-height-sampler.md),
// so a terrain object left over from the landscape we just left is never sampled.
let wantContinent = 0;
function continentOf(t) {
  try { return t.add(0x30).readPointer().add(0x28).readU32(); } catch (e) { return -1; }
}
Interceptor.replace(target, new NativeCallback(function (t, x, z, scale, a5, a6, a7, a8, lod, p10) {
  const h = orig(t, x, z, scale, a5, a6, a7, a8, lod, p10);
  if (!busy && row < N && (wantContinent === 0 || continentOf(t) === wantContinent)) {
    busy = true;
    const rows = Math.min(ROWS_PER_CHUNK, N - row);
    const heights = new Float32Array(rows * N), mats = new Uint16Array(rows * N);
    for (let r = 0; r < rows; r++) {
      const gz = OZ + ((row + r) - N / 2) * STEP;
      for (let c = 0; c < N; c++) {
        const gx = OX + (c - N / 2) * STEP;
        p6.writeU64(0); p7.writeU32(0);
        const y = orig(t, gx, gz, 40, p5, p6, p7, p8, 2, 1.7976931348623157e308);
        // p6 is the 8-byte CBiome* the sampler found (0 = no ground): test the whole pointer. The low byte alone
        // read a pointer ending in 00 as a miss and left NaN holes (pioneer-height-sampler.md, section 5).
        heights[r * N + c] = !p6.readU64().equals(0) ? (y - OY) / 10 : NaN;
        mats[r * N + c] = p7.readU32();
      }
    }
    send({ row, rows }, heights.buffer);
    send({ row, rows, mats: true }, mats.buffer);
    row += rows;
    if (row % 200 == 0 || row >= N) send({ progress: row, secs: (Date.now() - started) / 1000 });
    busy = false;
  }
  return h;
}, 'double', sig));
// rpc start([continent]): sample the grid again (after travelling to another continent, whose terrain the hooked object
// now is). With a continent id only calls on that continent's terrain object are used (classic islands: id = zone;
// Pioneer lands 464-468: 440-444; event islands 460-462: 436-438).
rpc.exports = { start(continent) { wantContinent = continent | 0; row = 0; started = Date.now(); return true; } };
send({ ready: true });
