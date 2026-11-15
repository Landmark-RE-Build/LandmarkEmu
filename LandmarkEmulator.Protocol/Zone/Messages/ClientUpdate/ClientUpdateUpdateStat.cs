// ClientUpdate 0x29 sub 6 (S→C): the player's own character stats (rewrite Phase 4 lane L9: new form with a Read; a
// legacy-form, write-only model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The player's own character stats (ClientUpdate 0x29, u16 sub 6; 0.695 reader FUN_142c492a0, handler FUN_142cd9980
    /// case 5): <c>u32 count, count × CharacterStat</c> [P]. The client stores each in its player data (+0x75670,
    /// FUN_142fd48b0) and then lets the local character copy its acceleration times into the animation (vtable +0x588).
    /// Game/Combat/CharacterStats holds the values (the live capture) and makes the records (CharacterStats.Records).
    /// A record is <c>{u32 stat, u8 type, then two u32 (type 0) or two f32}</c> (<see cref="StatData"/>), at least 13
    /// bytes.
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.UpdateStat, Direction.ToClient)]
    public sealed class ClientUpdateUpdateStat : ZoneMessage
    {
        public List<StatData> Stats { get; private set; } = new();

        public override void Read(GamePacketReader reader)
            => Stats = reader.ReadList(r =>
            {
                var stat = new StatData();
                stat.Read(r);
                return stat;
            }, 13);

        public override void Write(GamePacketWriter writer)
        {
            writer.Write((uint)Stats.Count);
            foreach (StatData stat in Stats)
                stat.Write(writer);
        }
    }
}
