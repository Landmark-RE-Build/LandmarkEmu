// PlayerTitleBase 0x94 sub 4 (C→S): the title the player chose to show (rewrite Phase 4 lane L4; the layout
// Game/Progression/Titles.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerTitleRequestSelect, 0x94 sub 4, C→S (Lua SelectPlayerTitle → 0.695 FUN_142e89ea0) [P]. Layout:
    /// <c>{u32 title id}</c>, 0 = no title. The server shows an owned title (or none) to everyone in the landscape with
    /// <see cref="PlayerUpdatePlayerTitle"/> (Game/Progression/Titles.Select).
    /// <para>Lenient, as the server always read it: a body shorter than the id reads with
    /// <see cref="ZoneMessage.Truncated"/> set (the server ignores it); bytes after the id are <see cref="Tail"/>, which
    /// the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerTitle, PlayerTitleSub.RequestSelect, Direction.ToServer)]
    public sealed class PlayerTitleRequestSelect : ZoneMessage
    {
        /// <summary>The title (the id of the item that grants it), 0 for none.</summary>
        public uint TitleId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU32(out uint id))
                Truncated = true;
            TitleId = id;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU32(TitleId);
            }
            writer.WriteBytes(Tail);
        }
    }
}
