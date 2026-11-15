// PropBase 0xED sub 2 (S→C): a prop's placement data (PropData), or the refusal of a placement or an edit (Phase 4 lane L3; written by hand in Game/Fixtures/Props.Create.cs and Props.Placement.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AccessReply (PropData), PropBase 0xED sub 2 (u8), S→C (reader FUN_142f08e10 / 0.695 FUN_142fa7b40, placement session FUN_142f1ab30 / 0.695 FUN_142fb9ba0). Layout: <c>{u64 player, bool success, [u32 error, u64 detail when
    /// not success], u64 prop, u32 prop id, str name, 5 × u32, bool new placement, vec4 rotation, u32, u32 name id, u8 placement flags, two lists, str, u32, u32}</c> (the reply status block, client reader FUN_142fa8940 [P]). The answer to <see cref="PropAccess"/>, and what starts a palette placement once the client has the prop's full data. A refusal (success false) makes the client reset its placement state and animation (FUN_142fe7780) and show the error; error 0 resets it silently (the server's cancel before a re-zone). Without the refusal the client was left holding a prop it could neither move nor cancel. A refusal carries the defaults (<see cref="Refusal"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.AccessReply, Direction.ToClient)]
    public sealed class PropAccessReply : ZoneMessage
    {
        public ulong Player { get; set; }
        public bool Success { get; set; }
        /// <summary>Reply +0x24, on the wire only when <see cref="Success"/> is false. Placement errors (FUN_142f1ab30): 4 chest cap (the cap in ErrorDetail), 5 rule failure, 6 PropLocInvalid, 7 no-trade item, 8 rule set, 10 no claim permission, 11 chest holds soulbound items, 13 the site is in Play Mode (or not in edit mode); codes 4-8 / 10-13 show a message.</summary>
        public uint ErrorCode { get; set; }
        /// <summary>Reply +0x28, on the wire only when <see cref="Success"/> is false: the chest cap with error 4, else 0.</summary>
        public ulong ErrorDetail { get; set; }
        public ulong Prop { get; set; }
        public uint PropId { get; set; }
        /// <summary>The prop's own name (empty: none).</summary>
        public string Name { get; set; } = "";
        /// <summary>Five u32 the server sends 0 [?].</summary>
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        /// <summary>
        /// +0x6c "new placement": the session only starts while the client is waiting for its own request (+0x159) or with
        /// this set; for a palette placement the 0.589 client clears the wait before the reply arrives, so it must be set.
        /// For a placed prop (Access: move / fine-tune) the client is waiting, and the flag must be clear: with it set
        /// FUN_142f1ab30 takes the new-placement path and never starts the fine-tune handles (tool state 7 →
        /// FUN_142f21d20). A refusal sends it set.
        /// </summary>
        public bool NewPlacement { get; set; } = true;
        public Vector4 Rotation { get; set; } = new(0f, 0f, 0f, 1f);
        /// <summary>A u32 the server sends 0 [?].</summary>
        public uint Unknown5 { get; set; }
        public uint NameId { get; set; }
        /// <summary>The placement flags (reader +0x88, copied by the session start to the prop tool's +0x178): 0x20 Escape
        /// restores the prop, else 0x40 Escape recycles it, else Escape sends it to the inventory (see Game/Fixtures/Props.Create.cs).</summary>
        public byte PlacementFlags { get; set; }
        /// <summary>The counts of two lists the server sends empty (their entries not traced) [?].</summary>
        public uint ListACount { get; set; }
        public uint ListBCount { get; set; }
        /// <summary>A string the server sends empty [?].</summary>
        public string Unknown6 { get; set; } = "";
        /// <summary>Two u32 the server sends 0 [?].</summary>
        public uint Unknown7 { get; set; }
        public uint Unknown8 { get; set; }

        /// <summary>A refusal for <paramref name="player"/>: success false, the error, and every other field at its default
        /// (no prop, a new placement, the identity rotation).</summary>
        public static PropAccessReply Refusal(ulong player, uint error, ulong detail = 0)
            => new() { Player = player, Success = false, ErrorCode = error, ErrorDetail = detail };

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            PropReplyStatus.Read(reader, out bool success, out uint errorCode, out ulong detail);
            Success = success;
            ErrorCode = errorCode;
            ErrorDetail = detail;
            Prop = reader.ReadU64();
            PropId = reader.ReadU32();
            Name = reader.ReadStr();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
            NewPlacement = reader.ReadBool();
            Rotation = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Unknown5 = reader.ReadU32();
            NameId = reader.ReadU32();
            PlacementFlags = reader.ReadU8();
            ListACount = reader.ReadU32();
            ListBCount = reader.ReadU32();
            Unknown6 = reader.ReadStr();
            Unknown7 = reader.ReadU32();
            Unknown8 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            PropReplyStatus.Write(writer, Success, ErrorCode, ErrorDetail);
            writer.WriteU64(Prop);
            writer.WriteU32(PropId);
            writer.WriteStr(Name ?? "");
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU32(Unknown4);
            writer.WriteBool(NewPlacement);
            writer.Write(Rotation);
            writer.WriteU32(Unknown5);
            writer.WriteU32(NameId);
            writer.WriteU8(PlacementFlags);
            writer.WriteU32(ListACount);
            writer.WriteU32(ListBCount);
            writer.WriteStr(Unknown6 ?? "");
            writer.WriteU32(Unknown7);
            writer.WriteU32(Unknown8);
        }
    }
}
