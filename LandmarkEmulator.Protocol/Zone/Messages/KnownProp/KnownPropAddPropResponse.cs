// KnownProp 0x115 sub 1 (S→C): a prop learned (rewrite Phase 4 lane L5; written by hand in Game/Production/RecipeBook before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// KnownPropPacketAddPropResponse, KnownProp 0x115 sub 1, S→C (reader FUN_142e64760 and handler FUN_142e65310, as the old
    /// notes give them) [P: 1× in play]. Layout: <c>{u32 prop, u32 name text}</c>: the prop is added to the client's known
    /// props (+0x7adf8); a name text above 0 makes the client show its own notice "You have learned a new prop"
    /// (Learned.Prop) with that name (Game/Production/RecipeBook.SendKnownProp: the prop's own name).
    /// </summary>
    [ZoneMessage(ZoneBase.KnownProp, KnownPropSub.AddPropResponse, Direction.ToClient)]
    public sealed class KnownPropAddPropResponse : ZoneMessage
    {
        /// <summary>The prop learned.</summary>
        public uint PropId { get; set; }
        /// <summary>The name text shown (0: no notice).</summary>
        public uint NameId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            PropId = reader.ReadU32();
            NameId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(PropId);
            writer.WriteU32(NameId);
        }
    }
}
