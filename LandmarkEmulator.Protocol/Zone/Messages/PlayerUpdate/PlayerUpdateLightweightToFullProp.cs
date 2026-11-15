// PlayerUpdate 0x26 sub 0x63 (S->C): a lightweight prop becomes a full entity (rewrite Phase 4 lane L11; a legacy-form
// model on the PlayerUpdateLightweightToFullPropWire opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Turns a lightweight prop into a full entity (PlayerUpdate 0x63, reader FUN_142bb2ae0, handler FUN_142c459f0).
    /// The client asks for it (FullCharacterDataRequest) after AddLightweightProp, and its prop placement session
    /// (FUN_142f1ab30) can only grab a prop that is full. Body = the LightweightToFullNpc base (FUN_142b8f230) with
    /// everything empty, then string, u32, byte array. Found by transient id, which must match the spawn.
    /// <para>Layout: <c>{u32 transient id (2-bit length), u32 bubble colour, u32 bubble background, u32, u32
    /// attachments, str, str, str, u32 disposition, rest}</c>; the rest is what the server always sends after the
    /// disposition (<see cref="DefaultRest"/>, its fields in the comments of <see cref="WriteDefaultRest"/>), kept as
    /// bytes (<see cref="Rest"/>) so a read model writes back what it read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.LightweightToFullProp, Direction.ToClient)]
    public sealed class PlayerUpdateLightweightToFullProp : ZoneMessage
    {
        public uint TransientId { get; set; }

        // The shared base is applied over the entity's defaults unconditionally in 0.695 (FUN_142d532f0), so those
        // defaults are sent (trace/0695/agent-leads2-a.md L85) [P]: chat-bubble colours, expected speed 8.0, +0xb8 100,
        // +0x248 2, +0x250 / +0x254 unset; disposition 2 (the client default, friendly) [I].

        /// <summary>The chat bubble's colour (the entity default 0xFFFFFF).</summary>
        public uint BubbleColor { get; set; } = 0xFFFFFF;
        /// <summary>The chat bubble's background (the entity default 0xD4E2F0).</summary>
        public uint BubbleBackground { get; set; } = 0xD4E2F0;
        /// <summary>The u32 after the colours [?]; sent 1.</summary>
        public uint Unknown0C { get; set; } = 1;
        /// <summary>The attachment list's count [?: entries not modelled]; sent 0.</summary>
        public uint Attachments { get; set; }
        /// <summary>The three strings of the base [?]; sent empty.</summary>
        public string Unknown14 { get; set; } = "";
        public string Unknown18 { get; set; } = "";
        public string Unknown1C { get; set; } = "";

        /// <summary>
        /// +0x90 → entity +0x147c: 0 hostile, 1 neutral, 2 friendly (the client default, kept for placed props). Gathering
        /// nodes are neutral, which puts them in the client's harvest target slot 9 (Gathering.Health.cs).
        /// </summary>
        public uint Disposition { get; set; } = 2;

        /// <summary>Everything after the disposition (the server's constant <see cref="DefaultRest"/>).</summary>
        public byte[] Rest { get; set; } = DefaultRest;

        /// <summary>What the server sends after the disposition, written once by <see cref="WriteDefaultRest"/>.</summary>
        public static byte[] DefaultRest => defaultRest ??= GamePacketWriter.Build(WriteDefaultRest);
        private static byte[] defaultRest;

        public override void Read(GamePacketReader reader)
        {
            TransientId = reader.ReadUInt2BitLength();
            BubbleColor = reader.ReadU32();
            BubbleBackground = reader.ReadU32();
            Unknown0C = reader.ReadU32();
            Attachments = reader.ReadU32();
            Unknown14 = reader.ReadStr();
            Unknown18 = reader.ReadStr();
            Unknown1C = reader.ReadStr();
            Disposition = reader.ReadU32();
            Rest = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteUIntWith2BitLength((int)TransientId);
            writer.WriteU32(BubbleColor);
            writer.WriteU32(BubbleBackground);
            writer.WriteU32(Unknown0C);
            writer.WriteU32(Attachments);
            writer.WriteStr(Unknown14);
            writer.WriteStr(Unknown18);
            writer.WriteStr(Unknown1C);
            writer.WriteU32(Disposition);
            writer.WriteBytes(Rest);
        }

        /// <summary>The base's fields after the disposition and the prop part, as the server always sends them.</summary>
        private static void WriteDefaultRest(GamePacketWriter w)
        {
            for (int i = 0; i < 2 + 3 + 3; i++) // +0x94 .. +0xb0
                w.Write(0u);
            w.Write(System.BitConverter.SingleToUInt32Bits(8f));   // +0xb4 expected speed
            w.Write(100u);                 // +0xb8 (default 100)
            w.Write(0u);                   // +0xbc
            w.Write(0u);                   // +0xc0
            // FUN_142b84f30: u32, string, string, u32, string.
            w.Write(0u);
            w.Write("");
            w.Write("");
            w.Write(0u);
            w.Write("");
            for (int i = 0; i < 4 + 2; i++)
                w.Write(0u);
            w.Write(0ul);
            w.Write(0u);
            w.Write((byte)0);              // Target: none
            w.Write(0u);                   // character variables
            w.Write(0u);
            w.Write(0u);
            for (int i = 0; i < 4 + 9; i++)
                w.Write(0u);
            w.Write((byte)0);              // +0x244
            w.Write((byte)2);              // +0x248 (default 2)
            w.Write(0u);                   // +0x24c
            w.Write(uint.MaxValue);        // +0x250 unset
            w.Write(uint.MaxValue);        // +0x254 unset
            w.Write(0u);                   // list (0xd8-byte entries)
            w.Write(0ul);
            w.Write(0u);
            w.Write(0u);                   // effects
            w.Write(0u);                   // byte array
            for (int i = 0; i < 4; i++)
                w.Write(0u);
            w.Write(0u);                   // u32 list
            // Prop part.
            w.Write("");
            w.Write(0u);
            w.Write(0u);                   // byte array
        }
    }
}
