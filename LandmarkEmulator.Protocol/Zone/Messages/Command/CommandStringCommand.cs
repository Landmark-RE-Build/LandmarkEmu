// Command 0x1E sub 0x43 (C→S): a "/name args" from the zone's command list (rewrite Phase 5, lane L13; Game/Characters/Emotes.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientCommandPacket, Command 0x1E sub 0x43, C→S (0.695 writer FUN_143316f90; the id table names the sub
    /// StringCommand) [P]. Layout: <c>{str name, u32 n, n × str argument, tail}</c>: a command of the zone's list
    /// (<see cref="CommandCommandList"/>) and the words typed after it ("/emote 4" = "emote", ["4"]). The server reads at
    /// most <see cref="MaxArguments"/> arguments, as the old reader did; any further bytes (more arguments included) are
    /// the <see cref="Tail"/>. Read strictly: a body that ends early is dropped (Game/Characters/Emotes.cs runs the
    /// command).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.StringCommand, Direction.ToServer)]
    public sealed class CommandStringCommand : ZoneMessage
    {
        /// <summary>The arguments the server reads at most; the client's count is kept in <see cref="Count"/>.</summary>
        public const uint MaxArguments = 16;

        public string Name { get; set; } = "";

        public List<string> Arguments { get; set; } = new();

        /// <summary>
        /// The argument count on the wire: the client's (kept by Read; it can be more than the <see cref="MaxArguments"/>
        /// that <see cref="Arguments"/> holds, the rest being in the <see cref="Tail"/>), else the list's.
        /// </summary>
        public uint Count => Arguments.Count >= MaxArguments ? Math.Max(count, (uint)Arguments.Count) : (uint)Arguments.Count;

        /// <summary>The count Read found.</summary>
        private uint count;
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            count = reader.ReadU32();
            Arguments = new List<string>();
            for (uint i = 0; i < count && i < MaxArguments; i++)
                Arguments.Add(reader.ReadStr());
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name);
            writer.WriteU32(Count);
            foreach (string argument in Arguments)
                writer.WriteStr(argument);
            writer.WriteBytes(Tail);
        }
    }
}
