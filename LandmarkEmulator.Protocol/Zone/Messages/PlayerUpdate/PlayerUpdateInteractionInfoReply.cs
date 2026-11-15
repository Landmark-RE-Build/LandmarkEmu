// PlayerUpdate 0x26 sub 0x6A (S→C): how the client may interact with entities (Phase 4 lane L3; a legacy write-only
// model, InteractionInfoReply, before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InteractionInfoReply, PlayerUpdate 0x26 sub 0x6A, S→C (reader FUN_142bb27b0 / entry FUN_142b86ae0, handler
    /// FUN_142ee6b90; the 0.695 handler FUN_142f85860) [P]. Layout: <c>{u32 n, n × Entry}</c>, Entry <c>{u64 guid, u32
    /// type, u32 cursor in reach, u32 cursor out of reach, u32 other cursor in reach, u32 other cursor out of reach, u32,
    /// f32 sphere radius, f32 range, bool outline}</c> (docs/protocol.md 4.1). The answer to the client's
    /// InteractionInfoRequest (0x69) for the entities the server flagged (DynamicInteractionFlagging); the client applies
    /// a reply whether or not it asked, and type 0 clears the interactable state.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.InteractionInfoReply, Direction.ToClient)]
    public sealed class PlayerUpdateInteractionInfoReply : ZoneMessage
    {
        /// <summary>
        /// Interaction type (entity +0x4a28): 0 none, 1 not known yet (client asks again), 3 interactable (hover
        /// cursor, highlight, click sends Command InteractRequest).
        /// </summary>
        public const uint None = 0, Interactable = 3;

        public sealed class Entry : IZoneRecord
        {
            public const uint MinimumSize = 8 + 4 + 4 * 4 + 4 + 4 + 4 + 1;

            public ulong Guid { get; set; }
            public uint Type { get; set; }
            /// <summary>
            /// Mouse cursors (Cursors.txt ids) the client shows while hovering the entity (FUN_142e26a10 → entity
            /// +0x2188 in reach / +0x218c out of reach for an interactable; <see cref="OtherCursorInReach"/> /
            /// <see cref="OtherCursorOutOfReach"/> +0x2190 / +0x2194 otherwise; read by the hover handler FUN_143328810).
            /// 0 = the normal arrow, 10 = cursor_interaction_generic. The server sends both pairs the same.
            /// </summary>
            public uint CursorInReach { get; set; }
            public uint CursorOutOfReach { get; set; }
            public uint OtherCursorInReach { get; set; }
            public uint OtherCursorOutOfReach { get; set; }
            /// <summary>A u32 the server sends 0 [?].</summary>
            public uint Unknown18 { get; set; }
            /// <summary>
            /// +0x20 the entity's interaction sphere radius in metres: when not negative the 0.695 handler FUN_142f85860
            /// calls FUN_142ec2b40, which stores it at entity +0x411c and rebuilds the entity's interaction sphere
            /// (centre +0x4120, radius +0x4130); at 0 FUN_142ea4230 falls back to the zone's default interaction range
            /// (ClientGameSettings.DefaultInteractionRange) [P use; I name]. Negative keeps the client's value.
            /// </summary>
            public float SphereRadius { get; set; } = -1f;
            /// <summary>Interaction range in metres; negative keeps the client's value.</summary>
            public float Range { get; set; } = -1f;
            /// <summary>
            /// Hover outline (entity +0x4a30): the interaction highlighter (FUN_143324bd0) draws no outline while it is 0.
            /// </summary>
            public bool Outline { get; set; }

            public void Read(GamePacketReader reader)
            {
                Guid = reader.ReadU64();
                Type = reader.ReadU32();
                CursorInReach = reader.ReadU32();
                CursorOutOfReach = reader.ReadU32();
                OtherCursorInReach = reader.ReadU32();
                OtherCursorOutOfReach = reader.ReadU32();
                Unknown18 = reader.ReadU32();
                SphereRadius = reader.ReadF32();
                Range = reader.ReadF32();
                Outline = reader.ReadBool();
            }

            public void Write(GamePacketWriter writer)
            {
                writer.WriteU64(Guid);
                writer.WriteU32(Type);
                writer.WriteU32(CursorInReach);
                writer.WriteU32(CursorOutOfReach);
                writer.WriteU32(OtherCursorInReach);
                writer.WriteU32(OtherCursorOutOfReach);
                writer.WriteU32(Unknown18);
                writer.WriteF32(SphereRadius);
                writer.WriteF32(Range);
                writer.WriteBool(Outline);
            }
        }

        public List<Entry> Entries { get; set; } = new();

        public override void Read(GamePacketReader reader) => Entries = reader.ReadRecords<Entry>(Entry.MinimumSize);

        public override void Write(GamePacketWriter writer) => writer.WriteRecords(Entries);
    }
}
