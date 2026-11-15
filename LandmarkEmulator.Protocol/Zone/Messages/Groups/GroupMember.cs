// A group member's party-frame record as the Groups family 0x2B carries it (rewrite Phase 4, lane L1a; a record of this
// family only, so it lives next to its messages: AddGroup 0x11, AddMember 0x12 and UpdateMember 0x13 carry it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A member record (reader FUN_142d3ebe0; the party frame's row fillers 0.589 FUN_142d56350 / FUN_142d560a0 = 0.695
    /// FUN_142df4460 / FUN_142df41b0) [P]: <c>{GroupPlayer player, 5 + 3 × u32, bool, bool, u32, u64 link id, u32 world,
    /// u32 zone name text, u32 instance, u32 world name text, f32 × 3 position, 4 × u32, u64, u32, u32, bool knocked out,
    /// u32 n × GroupMemberResource}</c>. In the client's member:
    /// <list type="bullet">
    ///   <item>the link id at +0xf8 is compared with DAT_14543cd00, a .bss global with no writer = 0, so anything but 0
    ///     shows the member "IsLinkdead";</item>
    ///   <item>world +0x100 and instance +0x108 both equal to the viewer's own record make the member "IsInZone", with
    ///     "Distance" from the position (+0x110, FUN_142df41b0);</item>
    ///   <item>the zone name text (+0x104) and world name text (+0x10c) are looked up in the text table DAT_145431178
    ///     (vtable +0x10) for the row's "ZoneName" / "WorldNameId" ("InvalidZone" / "InvalidWorld" when absent,
    ///     FUN_142df4460);</item>
    ///   <item>knocked out is at +0x140; the resources are the frame's bars.</item>
    /// </list>
    /// The status fields <see cref="Unknown0"/> .. <see cref="Unknown17"/> are sent as defaults (agent-leads-sweep.md
    /// L122); their meaning is open (OPEN-LEADS). Before 2026-10-17 the landscape id went in +0x104 (the frame showed
    /// "InvalidZone") and 0 in +0x10c.
    /// </summary>
    public sealed class GroupMember : IZoneRecord
    {
        /// <summary>The member (kind 0 in a member record).</summary>
        public GroupPlayer Player { get; set; } = new();
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        public uint Unknown7 { get; set; }
        /// <summary>Sent as true.</summary>
        public bool Unknown8 { get; set; } = true;
        public bool Unknown9 { get; set; }
        public uint Unknown10 { get; set; }
        /// <summary>The link id (+0xf8): 0 = connected, anything else = "IsLinkdead".</summary>
        public ulong LinkId { get; set; }
        /// <summary>The world (+0x100); the zone always writes 1 (with <see cref="Instance"/> it decides "IsInZone").</summary>
        public uint World { get; set; } = 1;
        /// <summary>The landscape's name text (+0x104, "ZoneName").</summary>
        public uint ZoneNameText { get; set; }
        /// <summary>The instance (+0x108): the server writes the landscape id.</summary>
        public uint Instance { get; set; }
        /// <summary>The world's name text (+0x10c, "WorldNameId").</summary>
        public uint WorldNameText { get; set; }
        /// <summary>The position (+0x110, "Distance" / "InGroupBonusRange").</summary>
        public Vector3 Position { get; set; }
        public uint Unknown11 { get; set; }
        public uint Unknown12 { get; set; }
        public uint Unknown13 { get; set; }
        public uint Unknown14 { get; set; }
        public ulong Unknown15 { get; set; }
        public uint Unknown16 { get; set; }
        public uint Unknown17 { get; set; }
        /// <summary>Knocked out (+0x140).</summary>
        public bool KnockedOut { get; set; }
        /// <summary>The bars the party frame shows.</summary>
        public List<GroupMemberResource> Resources { get; set; } = new();

        /// <summary>
        /// The bytes of a record the social service passes on unread (<see cref="Relay"/>); null for a record built or
        /// read here. A field, not a property: it is not part of the record's fields.
        /// </summary>
        private byte[] relayed;

        /// <summary>
        /// A record as the zone that hosts the member wrote it (<see cref="ToBytes"/>, sent to the social service in a
        /// GroupMemberRow), which the service passes on unread inside AddGroup / AddMember / UpdateMember: it writes these
        /// bytes as they are (the service only hides the location or marks the member linkdead on them, GroupService).
        /// </summary>
        public static GroupMember Relay(byte[] record) => new() { relayed = record ?? Array.Empty<byte>() };

        /// <summary>
        /// The record's bytes, and where its location block (the <see cref="World"/> field) starts, counted from the
        /// record's first byte: the social service hides the location from members on other worlds there and marks a
        /// member between worlds linkdead through the link id just before it (SocialServer GroupService HideLocation /
        /// MarkLinkdead). A relayed record (<see cref="Relay"/>) gives its bytes and -1.
        /// </summary>
        public byte[] ToBytes(out int locationOffset)
        {
            var writer = new GamePacketWriter();
            Write(writer, out locationOffset);
            return writer.ToArray();
        }

        public void Read(GamePacketReader reader)
        {
            relayed = null;
            Player = reader.ReadRecord<GroupPlayer>();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadU32();
            Unknown7 = reader.ReadU32();
            Unknown8 = reader.ReadBool();
            Unknown9 = reader.ReadBool();
            Unknown10 = reader.ReadU32();
            LinkId = reader.ReadU64();
            World = reader.ReadU32();
            ZoneNameText = reader.ReadU32();
            Instance = reader.ReadU32();
            WorldNameText = reader.ReadU32();
            Position = new Vector3(reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Unknown11 = reader.ReadU32();
            Unknown12 = reader.ReadU32();
            Unknown13 = reader.ReadU32();
            Unknown14 = reader.ReadU32();
            Unknown15 = reader.ReadU64();
            Unknown16 = reader.ReadU32();
            Unknown17 = reader.ReadU32();
            KnockedOut = reader.ReadBool();
            Resources = reader.ReadRecords<GroupMemberResource>(GroupMemberResource.Size);
        }

        public void Write(GamePacketWriter writer) => Write(writer, out _);

        private void Write(GamePacketWriter writer, out int locationOffset)
        {
            if (relayed != null)
            {
                writer.WriteBytes(relayed);
                locationOffset = -1;
                return;
            }
            int start = writer.Count;
            writer.WriteRecord(Player);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU32(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteU32(Unknown6);
            writer.WriteU32(Unknown7);
            writer.WriteBool(Unknown8);
            writer.WriteBool(Unknown9);
            writer.WriteU32(Unknown10);
            writer.WriteU64(LinkId);
            locationOffset = writer.Count - start;
            writer.WriteU32(World);
            writer.WriteU32(ZoneNameText);
            writer.WriteU32(Instance);
            writer.WriteU32(WorldNameText);
            writer.WriteF32(Position.X);
            writer.WriteF32(Position.Y);
            writer.WriteF32(Position.Z);
            writer.WriteU32(Unknown11);
            writer.WriteU32(Unknown12);
            writer.WriteU32(Unknown13);
            writer.WriteU32(Unknown14);
            writer.WriteU64(Unknown15);
            writer.WriteU32(Unknown16);
            writer.WriteU32(Unknown17);
            writer.WriteBool(KnockedOut);
            writer.WriteRecords(Resources);
        }
    }
}
