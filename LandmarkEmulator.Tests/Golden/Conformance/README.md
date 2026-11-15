# Conformance goldens

What the capture parser's `conformance` verb (`LandmarkEmulator.Parser/ZoneConformance.cs`, rewrite step W3.7;
docs/refactor-plan.md "Packet models") reports for the captured dumps: every packet decoded by its model, written
again by that model and compared with the captured bytes.

| File | Test | What it records |
|---|---|---|
| `PacketDumps.txt` | `Packets/ConformanceGoldenTests` | The report of `LandmarkEmulator.Tests/Data/PacketDumps` (whole server packets): a packet count per direction, opcode, model and outcome, then each dump its model does not write back exactly, with the first difference or the error, then the totals. |

The golden pins today's mismatches so that a new one fails. The mismatches are leads, not fixed in Part 1 of the
rework: a model that starts or stops reproducing a dump (a layout fix traced in the client, or a new model) re-records
this file in its own commit, which names the changed lines.
