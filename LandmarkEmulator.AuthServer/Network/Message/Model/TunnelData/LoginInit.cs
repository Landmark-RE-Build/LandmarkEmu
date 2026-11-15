namespace LandmarkEmulator.AuthServer.Network.Message.Model.TunnelData
{
    [TunnelData(TunnelDataType.LoginInit)]
    public class LoginInit : ITunnelData
    {
        public uint GetSize() => 0;

        public void Read(GamePacketReader reader)
        {
        }

        public void Write(GamePacketWriter writer)
        {
        }
    }
}
