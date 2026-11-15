// Which way a zone packet travels (docs/refactor-plan.md, "Packet models": the registry is keyed by direction).
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// The direction of a zone packet. The client may use one (family, sub) for two different layouts, one each way, so the
    /// message registry keeps one table per direction; a model whose layout is the same both ways says
    /// <see cref="Both"/> and goes into both.
    /// </summary>
    public enum Direction
    {
        /// <summary>Client to server and server to client, one layout (also every legacy model, which had no direction).</summary>
        Both = 0,
        /// <summary>Client to server: the client writes it, the server reads it.</summary>
        ToServer = 1,
        /// <summary>Server to client: the server writes it, the client reads it.</summary>
        ToClient = 2,
    }
}
