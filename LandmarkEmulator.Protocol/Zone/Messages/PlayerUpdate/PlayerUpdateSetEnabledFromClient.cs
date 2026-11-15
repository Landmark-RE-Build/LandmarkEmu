// PlayerUpdate 0x26 sub 0x73 (C→S): the client's SetEnabled (wave D1 lane L3; read as the raw legacy
// PlayerUpdateSetEnabledRequest before, retired in Phase 5 core step 5).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetEnabled, PlayerUpdate 0x26 sub 0x73, C→S (client writer FUN_143005b30). Layout: <c>{u64 entity, bool enabled}</c>,
    /// the body of the server's own <see cref="PlayerUpdateSetEnabled"/>. The server does nothing with it but log the
    /// body (Network/Handlers/Fixtures, PlayerUpdateHandler.SetEnabledFromClient, as the handler of the retired legacy
    /// PlayerUpdateSetEnabledRequest did).
    /// <para>Lenient, as the server always read it (the whole body, never refused): a body shorter than its fields reads
    /// no field (<see cref="ZoneMessage.Truncated"/>, every byte in <see cref="Tail"/>); bytes after the flag are the
    /// <see cref="Tail"/> too, so a longer body reads without the trailing-bytes warning.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.SetEnabled, Direction.ToServer)]
    public sealed class PlayerUpdateSetEnabledFromClient : ZoneMessage
    {
        /// <summary>The fields' size: read only when the body has all of them.</summary>
        private const uint Size = 9;

        /// <summary>The entity switched on or off.</summary>
        public ulong Entity { get; set; }
        /// <summary>On (true) or off.</summary>
        public bool Enabled { get; set; }
        /// <summary>Bytes the fields did not take (the whole body when it is too short for them).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                Entity = reader.ReadU64();
                Enabled = reader.ReadBool();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Entity);
                writer.WriteBool(Enabled);
            }
            writer.WriteBytes(Tail);
        }
    }
}
