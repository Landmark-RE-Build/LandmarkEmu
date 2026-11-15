// Command 0x1E sub 0x44 (S→C): the zone's command list (rewrite Phase 5, lane L13; Game/Characters/Emotes.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandListPacket, Command 0x1E sub 0x44, S→C (0.695 handler FUN_14330df60, zone list handler FUN_1433bad50 →
    /// FUN_142dd7560) [P]. Layout: <c>{u32 n, n × str name, u32 source}</c>, source (<see cref="Scope"/>) 1 = zone. The
    /// client registers each name as a "/name" command (DynamicCommands.log "Command from server"); typing one sends
    /// <see cref="CommandStringCommand"/>. Sent at zone-in by Game/Characters/Emotes.cs.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.CommandList, Direction.ToClient)]
    public sealed class CommandCommandList : ZoneMessage
    {
        public List<string> Names { get; set; } = new();

        /// <summary>The list's source, 1 = zone (named Scope: <see cref="ZoneMessage.Source"/> is the bytes read).</summary>
        public uint Scope { get; set; } = 1;

        public override void Read(GamePacketReader reader)
        {
            Names = reader.ReadList(r => r.ReadStr(), 4);
            Scope = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteList(Names, (w, name) => w.WriteStr(name));
            writer.WriteU32(Scope);
        }
    }
}
