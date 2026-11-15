// TeleportBase 0xFC sub 8 (C->S): the game editor's Go To (rewrite Phase 4 lane L11; read in Game/World/Travel.cs by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TeleportIntraZoneRequest, TeleportBase 0xFC sub 8, C→S: the game editor's Go To (0.695 sender FUN_1430c8260, from FUN_14343ecd0: a spot next to
    /// the prop). Served only for a player editing a game, to a point on that game's build site
    /// (Game/World/Travel.IntraZone, InstancedGames.MayGoTo). Layout: <c>{f32 x, f32 y, f32 z, f32 w, u64 target (0), u8}</c>.
    /// <para>Lenient, as the server always read it: a body shorter than 16 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server ignores it); the u64 target and the u8 after the point are <see cref="Tail"/>, which the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.IntraZoneRequest, Direction.ToServer)]
    public sealed class TeleportIntraZoneRequest : ZoneMessage
    {
        /// <summary>The fields' size: the server read them only when the body had all of them.</summary>
        private const uint Size = 16;

        /// <summary>Where to (local metres).</summary>
        public float X { get; set; }
        /// <summary>Where to.</summary>
        public float Y { get; set; }
        /// <summary>Where to.</summary>
        public float Z { get; set; }
        /// <summary>The position's w (1); not read by the server.</summary>
        public float W { get; set; }
        /// <summary>The u64 target (0) and the u8 after the point [?: the u8's meaning], never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                X = reader.ReadF32();
                Y = reader.ReadF32();
                Z = reader.ReadF32();
                W = reader.ReadF32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteF32(X);
                writer.WriteF32(Y);
                writer.WriteF32(Z);
                writer.WriteF32(W);
            }
            writer.WriteBytes(Tail);
        }
    }
}
