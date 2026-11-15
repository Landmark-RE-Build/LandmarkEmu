// TeleportBase 0xFC sub 9 (C->S): a teleporter area's effect (rewrite Phase 4 lane L11; served by Game/Fixtures/Props.Movers.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TeleportPlayEffectRequest, TeleportBase 0xFC sub 9, C→S: a teleporter area asks for its departure / arrival effect on the player (0.695 sender
    /// FUN_1431736e0; PhysicsTeleportCallback FUN_1436db650 states 1 and 6, the effect ids from AreaProperties INT params;
    /// trace/0695/movers-695.md §4). Shown to the player and everyone near (Game/Fixtures/Props.TeleportEffect, lane L3,
    /// which takes this model). Layout: <c>{u64, u32 composite effect, u32 duration ms}</c>.
    /// <para>Lenient, as the server always read it: a body shorter than 16 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (nothing plays); bytes after the duration are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.PlayEffectRequest, Direction.ToServer)]
    public sealed class TeleportPlayEffectRequest : ZoneMessage
    {
        /// <summary>The fields' size: the server read them only when the body had all of them.</summary>
        private const uint Size = 16;

        /// <summary>The first u64 [?: not read by the server].</summary>
        public ulong Unknown0 { get; set; }
        /// <summary>The composite effect id (0, or one above 1 000 000, plays nothing).</summary>
        public uint Effect { get; set; }
        /// <summary>How long, in milliseconds (at most 10 s is played).</summary>
        public uint Duration { get; set; }
        /// <summary>Bytes after the duration, never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                Unknown0 = reader.ReadU64();
                Effect = reader.ReadU32();
                Duration = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Unknown0);
                writer.WriteU32(Effect);
                writer.WriteU32(Duration);
            }
            writer.WriteBytes(Tail);
        }
    }
}
