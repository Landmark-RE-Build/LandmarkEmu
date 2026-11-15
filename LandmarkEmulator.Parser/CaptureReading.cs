using LandmarkEmulator.AuthServer.Network.Message.Model.Shared;
using LandmarkEmulator.Shared.GameTable.Text;

namespace LandmarkEmulator.Parser
{
    /// <summary>
    /// How the capture tools read a captured message. The packet models' Read is the exact mirror of their Write (the
    /// server's own form, round-tripped by the tests), and a capture reads with it; what only a capture needs lives here:
    /// world names in the log, the text ids' strings appended to Name / Description (what Server.Read used to do).
    /// (SendSelfToClient had a capture reader of its own here until rewrite step W3.2, for the u32 length in front of its
    /// player data; the model reads that itself now.)
    /// </summary>
    public static class CaptureReading
    {
        /// <summary>Reads a captured message body into <paramref name="message"/>, the capture's way.</summary>
        public static void Read(IReadable message, GamePacketReader reader)
        {
            message.Read(reader);
            DecorateServers(message);
        }

        /// <summary>ServerListReply worlds: "Name (text of NameId)", "Description (text of DescriptionId)", for the log.</summary>
        public static void DecorateServers(IReadable message)
        {
            if (message is not ServerListReply list || TextManager.Instance == null)
                return;
            foreach (Server server in list.Servers)
            {
                server.Name += $" ({TextManager.Instance.GetTextForId(server.NameId)})";
                server.Description += $" ({TextManager.Instance.GetTextForId(server.DescriptionId)})";
            }
        }
    }
}
