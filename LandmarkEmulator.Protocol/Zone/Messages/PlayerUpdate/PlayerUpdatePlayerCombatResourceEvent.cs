// PlayerUpdate 0x26 sub 0x67 (S→C): PlayerCombatResourceEvent, a floating combat number (rewrite Phase 4 lane L10, the
// per-family recipe in docs/packets/recipe.md; written by hand in Game/Npc/Creatures.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerCombatResourceEvent, PlayerUpdate 0x26 sub 0x67, S→C (0.589 reader FUN_142b8e060; 0.695 record reader
    /// FUN_142c278c0; the dispatcher switches on sub − 1, so it is its case 0x66) [P]: <c>{u64 source, u64 target, u64,
    /// i32 change, u32 resource type, u32, u32, u32 ability name, bool, u32}</c>. The client shows a floating number when
    /// the local player is the source or the target (with its floating combat text on: console
    /// togglefloatingcombattext). The ability name is the combat spam's [*Ability*] text id (the record's +0x40, handed
    /// by FUN_14308e060 → FUN_14308de50 → FUN_142fe2240 to the spam builder FUN_142fe2840). The server sends the
    /// unnamed fields as 0 / false. Sent only to the players involved (Game.Npc.Creatures.SendCombatEvent).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.PlayerCombatResourceEvent, Direction.ToClient)]
    public sealed class PlayerUpdatePlayerCombatResourceEvent : ZoneMessage
    {
        public ulong SourceGuid { get; set; }
        public ulong TargetGuid { get; set; }
        /// <summary>[?] The u64 after the target; the server sends 0.</summary>
        public ulong Unknown10 { get; set; }
        /// <summary>The change (negative = damage).</summary>
        public int Change { get; set; }
        /// <summary>The resource type (1 health, 11 armour).</summary>
        public uint ResourceType { get; set; } = 1;
        /// <summary>[?] The server sends 0.</summary>
        public uint Unknown1C { get; set; }
        /// <summary>[?] The server sends 0.</summary>
        public uint Unknown20 { get; set; }
        /// <summary>The ability's text id (0 = no name).</summary>
        public uint AbilityName { get; set; }
        /// <summary>[?] The server sends false.</summary>
        public bool Unknown28 { get; set; }
        /// <summary>[?] The server sends 0.</summary>
        public uint Unknown29 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            SourceGuid = reader.ReadU64();
            TargetGuid = reader.ReadU64();
            Unknown10 = reader.ReadU64();
            Change = reader.ReadI32();
            ResourceType = reader.ReadU32();
            Unknown1C = reader.ReadU32();
            Unknown20 = reader.ReadU32();
            AbilityName = reader.ReadU32();
            Unknown28 = reader.ReadBool();
            Unknown29 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(SourceGuid);
            writer.WriteU64(TargetGuid);
            writer.WriteU64(Unknown10);
            writer.WriteI32(Change);
            writer.WriteU32(ResourceType);
            writer.WriteU32(Unknown1C);
            writer.WriteU32(Unknown20);
            writer.WriteU32(AbilityName);
            writer.WriteBool(Unknown28);
            writer.WriteU32(Unknown29);
        }
    }
}
