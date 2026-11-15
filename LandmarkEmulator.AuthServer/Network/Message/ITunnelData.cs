namespace LandmarkEmulator.AuthServer.Network.Message
{
    /// <summary>
    /// The body of a login tunnel packet (<see cref="Model.Shared.TunnelPacket"/>), picked by its type byte. Read, Write
    /// and GetSize are the ones of <see cref="IReadable"/>, <see cref="IWritable"/> and <see cref="ISize"/> (rewrite step
    /// W3.8), so the model checks of the tests and the parser see the tunnel data like every other model.
    /// </summary>
    public interface ITunnelData : IReadable, IWritable, ISize
    {
    }
}
