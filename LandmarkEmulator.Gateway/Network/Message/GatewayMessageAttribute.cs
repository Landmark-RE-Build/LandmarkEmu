namespace LandmarkEmulator.Gateway.Network.Message
{
    [AttributeUsage(AttributeTargets.Class)]
    public class GatewayMessageAttribute : Attribute
    {
        public GatewayMessageOpcode Opcode { get; }
        public ProtocolVersion Version { get; }

        /// <summary>
        /// A message the server sends and never takes from a client (rewrite step W3.8): its Read is for the parser and
        /// the tests, so the receive table leaves it out, as it did while the model had no Read. Set on the messages that
        /// were write-only before W3.8; the replies that already had a Read stay in the table as before.
        /// </summary>
        public bool ServerOnly { get; set; }

        public GatewayMessageAttribute(GatewayMessageOpcode opcode, ProtocolVersion version)
        {
            Opcode = opcode;
            Version = version;
        }
    }
}
