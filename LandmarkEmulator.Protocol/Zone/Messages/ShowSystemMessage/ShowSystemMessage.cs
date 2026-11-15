// ShowSystemMessage 0x69 (S→C): the client's own system line. The first pilot family of the packet models (rewrite step
// W0.7, docs/packets/recipe.md); the world (Game/ClientUi/SystemMessages.cs) and the social service wrote it by hand.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketShowSystemMessage, family 0x69 without a sub, S→C (0.589 reader FUN_142b8b220, and the 0.695 client's; handled
    /// in the zone dispatcher's case 0x2f) [P]. Layout: <c>{u32 text id, str key, u32 n × {str name, str value, u32 value
    /// text id}, u32, u32}</c>.
    /// <para>The client localizes the line itself (the key, a CodeStringMappings name, or else the text id), fills its
    /// <c>[*name*]</c> placeholders from the parameters (a parameter's value text id, when set, replaces its value
    /// string) and shows it through BaseClient::ShowSystemMessage (0.695 FUN_142d56570; 0.589 FUN_142cbd1b0 →
    /// FUN_143353140), the sink of its own system lines. The two u32 after the parameters are kept as
    /// <see cref="Unknown0"/> / <see cref="Unknown1"/>: the reader stores them, their meaning is open (OPEN-LEADS); the
    /// server always sends 0.</para>
    /// <para>Sent by the world (Game/ClientUi/SystemMessages: Show, ShowKey, and Chat.System's plain line) and by the
    /// social service (SocialServer ClientPackets.SystemMessage / SystemLine), both through <see cref="Of"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ShowSystemMessage, Direction.ToClient)]
    public sealed class ShowSystemMessage : ZoneMessage
    {
        /// <summary>The client text to show (0 when <see cref="Key"/> names it).</summary>
        public uint TextId { get; set; }

        /// <summary>The CodeStringMappings key of the text ("" when <see cref="TextId"/> gives it).</summary>
        public string Key { get; set; } = "";

        /// <summary>The <c>[*name*]</c> parameters, u32-counted.</summary>
        public List<ShowSystemMessageStringParam> Parameters { get; set; } = new();

        /// <summary>[?] u32 after the parameters; 0 from the server.</summary>
        public uint Unknown0 { get; set; }

        /// <summary>[?] the second u32 after the parameters; 0 from the server.</summary>
        public uint Unknown1 { get; set; }

        /// <summary>
        /// The line for client text <paramref name="textId"/>, or for the text named <paramref name="key"/> (a null key is
        /// ""), with these parameters (a null name or value is ""; no value text id). The one mapping both processes use.
        /// </summary>
        public static ShowSystemMessage Of(uint textId, string key, params (string Name, string Value)[] parameters)
            => new()
            {
                TextId = textId,
                Key = key ?? "",
                Parameters = parameters
                    .Select(p => new ShowSystemMessageStringParam { Name = p.Name ?? "", Value = p.Value ?? "" }).ToList(),
            };

        public override void Read(GamePacketReader reader)
        {
            TextId = reader.ReadU32();
            Key = reader.ReadStr();
            Parameters = reader.ReadRecords<ShowSystemMessageStringParam>(ShowSystemMessageStringParam.MinimumSize);
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TextId);
            writer.WriteStr(Key);
            writer.WriteRecords(Parameters);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
        }
    }
}
