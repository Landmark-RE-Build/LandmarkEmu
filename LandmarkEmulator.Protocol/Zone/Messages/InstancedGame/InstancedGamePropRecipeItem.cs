// InstancedGame 0x10D: one row of the game editor's prop list (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One row of <see cref="InstancedGamePropRecipe"/> (0.695 item reader FUN_1434d7f90): <c>{u32 id (the role, or a
    /// script prop row's ScriptPropId), u32 name text id, str, u32 rule index, u32 role, u32 slot, u64 prop (0 = not
    /// placed yet), bool, u32 team, bool optional, u32 ScriptPropId (0.695: item +0x44, which the recipe window
    /// FUN_1434f31e0 puts in the row's data source next to PropRuleIndex / PropRole / PropTeam / PropSlot and
    /// <see cref="InstancedGamePropRequest"/> echoes; 0 for role rows)}</c>.
    /// </summary>
    public sealed class InstancedGamePropRecipeItem : IZoneRecord
    {
        /// <summary>The fewest bytes one takes on the wire (the list read's count check).</summary>
        public const uint MinimumSize = 42;

        public uint Id { get; set; }
        public uint NameId { get; set; }
        public string Name { get; set; } = "";
        public uint RuleIndex { get; set; }
        public uint Role { get; set; }
        public uint Slot { get; set; }
        public ulong Prop { get; set; }
        public bool Unknown1 { get; set; }
        public uint Team { get; set; }
        public bool Optional { get; set; }
        public uint ScriptProp { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            NameId = reader.ReadU32();
            Name = reader.ReadStr();
            RuleIndex = reader.ReadU32();
            Role = reader.ReadU32();
            Slot = reader.ReadU32();
            Prop = reader.ReadU64();
            Unknown1 = reader.ReadBool();
            Team = reader.ReadU32();
            Optional = reader.ReadBool();
            ScriptProp = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteU32(NameId);
            writer.WriteStr(Name ?? "");
            writer.WriteU32(RuleIndex);
            writer.WriteU32(Role);
            writer.WriteU32(Slot);
            writer.WriteU64(Prop);
            writer.WriteBool(Unknown1);
            writer.WriteU32(Team);
            writer.WriteBool(Optional);
            writer.WriteU32(ScriptProp);
        }
    }
}
