// The base class of the new-form packet models (rewrite step W0.5, docs/refactor-plan.md "Packet models").
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// A zone packet model of the new form: one class per (family, sub, direction), <see cref="Read"/> and
    /// <see cref="Write"/> of the body only (never the opcode or sub bytes: the registry writes the header) and mirror
    /// images of each other. Nested records implement <see cref="IZoneRecord"/> instead.
    /// </summary>
    public abstract class ZoneMessage : IReadable, IWritable
    {
        public abstract void Read(GamePacketReader reader);

        public abstract void Write(GamePacketWriter writer);

        /// <summary>
        /// A lenient read ran short (the model's Read set it, after a <c>TryRead…</c> helper returned false): the handler
        /// sees the fallback values the old code used for a short body. Not part of the wire.
        /// </summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public bool Truncated { get; protected set; }

        /// <summary>
        /// The body exactly as it arrived (set by the dispatcher; empty for a model built in code). A handler that passes a
        /// client request on to another service forwards these bytes, never <see cref="Write"/>'s, so malformed input
        /// reaches the service as before. Not part of the wire and ignored by the round-trip tests.
        /// </summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public ReadOnlyMemory<byte> Source { get; set; }

        /// <summary>
        /// Reads a body that arrived without the dispatcher (a client request another process handed on, rewrite step
        /// W0.7: the services decode the same models the world does) the way the dispatcher reads one: the model with
        /// its <see cref="Source"/> set, or false when <see cref="Read"/> throws (the caller drops the request, as the
        /// dispatcher drops an unreadable packet). Bytes left over are allowed, as the dispatcher allows them.
        /// </summary>
        public static bool TryRead<T>(byte[] body, out T message) where T : ZoneMessage, new()
        {
            message = new T { Source = body };
            try
            {
                message.Read(new GamePacketReader(body));
                return true;
            }
            catch (Exception)
            {
                message = null;
                return false;
            }
        }
    }
}
