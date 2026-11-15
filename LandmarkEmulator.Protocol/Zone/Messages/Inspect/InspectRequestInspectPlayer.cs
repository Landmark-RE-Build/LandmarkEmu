// Inspect 0x91 sub 3 (C→S): RequestInspectPlayer (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; read by the legacy SubRequest8 model InspectRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestInspectPlayerPacket, InspectBase 0x91 sub 3, C→S (0.695): right-click another player → Inspect (Lua
    /// Ui.InspectPlayer). Layout: <c>{u64 character}</c>. Answered with <see cref="InspectStartInspect"/>
    /// (Game.Characters.Inspect.Start).
    /// <para>Lenient, as the server always took it: a body too short for the character reads it as 0 with
    /// <see cref="ZoneMessage.Truncated"/> set (the handler then counts the request unanswered, as before, and the body is
    /// <see cref="Tail"/>); bytes after the character are <see cref="Tail"/> too.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Inspect, InspectSub.RequestInspectPlayer, Direction.ToServer)]
    public sealed class InspectRequestInspectPlayer : ZoneMessage
    {
        /// <summary>The character to inspect.</summary>
        public ulong Character { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = !reader.TryReadU64(out ulong character);
            Character = character;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
                writer.WriteU64(Character);
            writer.WriteBytes(Tail);
        }
    }
}
