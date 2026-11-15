// Command 0x1E sub 0x4F0 (C→S): the admin /setmodel (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketSetModel, Command 0x1E sub 0x4F0, C→S (command FUN_1433b4110, writer FUN_14338bde0) [P].
    /// Layout: <c>{u64 target, u32 model, tail}</c>: the target at +0x20 (the admin target, else the invalid guid), the
    /// Models.txt model id at +0x28; the client prints "Processing set model model_id=[%d]". Read leniently, never
    /// throwing (CommandAdminReads): a body that ends before the last field is all <see cref="Tail"/>, with <see
    /// cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure path
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.SetModel, Direction.ToServer)]
    public sealed class CommandSetModel : ZoneMessage
    {
        /// <summary>Whose model: a player's guid, or the client's no-guid value (0) for the admin.</summary>
        public ulong Target { get; set; }
        /// <summary>The Models.txt model; 0 = the own body.</summary>
        public uint ModelId { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU64(out ulong target) && reader.TryReadU32(out uint modelId)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Target = target;
            ModelId = modelId;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Target);
                writer.WriteU32(ModelId);
            }
            writer.WriteBytes(Tail);
        }
    }
}
