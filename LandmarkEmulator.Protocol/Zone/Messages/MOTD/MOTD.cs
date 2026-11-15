// MOTD 0x5A (S→C, no sub): the message of the day (rewrite Phase 4 lane L12; written by hand in
// Game/Sessions/PlayerManager before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMOTD, family 0x5A without a sub, S→C (0.695 reader FUN_142bb0af0) [P]. Layout <c>{str subject, str body}</c>:
    /// the zone dispatcher shows "subject\nbody" through ShowSystemMessage and appends {Subject, body} to the
    /// UI.MessageOfTheDay data source. Sent once per login by Game/Sessions/PlayerManager (WorldServer.json MotdSubject /
    /// MotdBody).
    /// </summary>
    [ZoneMessage(ZoneBase.MOTD, Direction.ToClient)]
    public sealed class MOTD : ZoneMessage
    {
        public string Subject { get; set; } = "";
        public string Body { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Subject = reader.ReadStr();
            Body = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Subject);
            writer.WriteStr(Body);
        }
    }
}
