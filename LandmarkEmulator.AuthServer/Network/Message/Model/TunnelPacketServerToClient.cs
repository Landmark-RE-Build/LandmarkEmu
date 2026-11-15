namespace LandmarkEmulator.AuthServer.Network.Message.Model
{
    [AuthMessage(AuthMessageOpcode.TunnelPacketServerToClient, ProtocolVersion.LOGIN_ALL)]
    public class TunnelPacketServerToClient : TunnelPacket
    {
    }
}
