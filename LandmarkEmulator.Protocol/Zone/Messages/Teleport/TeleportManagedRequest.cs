// TeleportBase 0xFC sub 0x0A (C->S): a teleporter area's hop (rewrite Phase 4 lane L11; served by Game/Fixtures/Props.Movers.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TeleportManagedRequest, TeleportBase 0xFC sub 0x0A, C→S: a teleporter area once its effect has played (0.695 sender FUN_143173480; FUN_1436db650
    /// state 5): the player goes to the other teleporter of the same pack, on top of it (Game/Fixtures/Props.ManagedTeleport,
    /// lane L3, which takes this model). The guid is the pad's prop, area guid or
    /// group key (all are accepted). Layout: <c>{u64 guid, u8, u32 1, u32 0, u32 −1, u64, u64}</c>.
    /// <para>Lenient, as the server always read it: a body shorter than 8 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (nobody moves); the rest of the body is <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.ManagedRequest, Direction.ToServer)]
    public sealed class TeleportManagedRequest : ZoneMessage
    {
        /// <summary>The fields' size: the server read them only when the body had all of them.</summary>
        private const uint Size = 8;

        /// <summary>The pad (its prop guid, its area guid or its pack's group key).</summary>
        public ulong Guid { get; set; }
        /// <summary>The u8, the three u32 (1, 0, −1) and the two u64 after the guid [?], never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                Guid = reader.ReadU64();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Guid);
            }
            writer.WriteBytes(Tail);
        }
    }
}
