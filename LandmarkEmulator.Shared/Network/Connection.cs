using NLog;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

using LandmarkEmulator.Shared.Logging;
namespace LandmarkEmulator.Shared.Network
{
    public class Connection
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public delegate void MessageEvent(EndPoint state, byte[] message);
        /// <summary>
        /// Raised on <see cref="NetworkSession"/> creation for a new client.
        /// </summary>
        public event MessageEvent OnMessage;

        private IPAddress _host;
        private uint _port;
        private Thread udpThread;

        private bool connectionOpen = true;

        /// <summary>
        /// Creates a new <see cref="Connection"/> for the provided details that will listen to data receives and emit <see cref="MessageEvent"/>.
        /// </summary>
        /// <param name="host">Host IP Address to listed on</param>
        /// <param name="port">Port to listen on</param>
        public Connection(IPAddress host, uint port)
        {
            _host = host;
            _port = port;

            try
            {
                //Starting the UDP Server thread.
                udpThread = new Thread(new ThreadStart(StartReceiving));
                udpThread.Start();
            }
            catch (Exception e)
            {
                log.Error(e.ToString());
                udpThread.Abort();
            }
        }

        private void StartReceiving()
        {
            try
            {
                //Create a UDP socket.
                Socket soUdp = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                IPEndPoint localIpEndPoint = new IPEndPoint(_host, (int)_port);
                
                // We don't bind exclusively because we need to use the same socket address to send data in SendBytes.
                soUdp.ExclusiveAddressUse = false;
                soUdp.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                // On Windows, an ICMP "port unreachable" from a client that has gone away surfaces as
                // WSAECONNRESET on the next ReceiveFrom, which would kill this loop. Turn that off.
                if (OperatingSystem.IsWindows())
                {
                    const int SIO_UDP_CONNRESET = -1744830452;
                    soUdp.IOControl(SIO_UDP_CONNRESET, new byte[] { 0 }, null);
                }

                soUdp.Bind(localIpEndPoint);
                while (connectionOpen)
                {
                    // TODO: Make the UdpBufferSize something that is passed in.
                    byte[] buffer = new byte[512];
                    IPEndPoint tmpIpEndPoint = new IPEndPoint(_host, (int)_port);
                    EndPoint remoteEP = (tmpIpEndPoint);
                    int bytesReceived;
                    try
                    {
                        bytesReceived = soUdp.ReceiveFrom(buffer, ref remoteEP); // This is a blocking call. The thread will wait to hear back from the Socket
                    }
                    catch (SocketException se) when (se.SocketErrorCode == SocketError.ConnectionReset)
                    {
                        // A single client vanishing must not stop the server listening.
                        DebugCategories.Debug(log, DebugCat.Network, () => $"Ignoring connection reset from {remoteEP}.");
                        continue;
                    }
                    if (bytesReceived > 0)
                    {
                        Span<byte> data = new Span<byte>(buffer, 0, bytesReceived); // Remove the extra bytes that were unused in this packet.
                        // One bad datagram must never end this loop. Before this guard any exception from a session's
                        // packet handling (e.g. a 1-byte datagram: ProtocolPacket reads a u16 opcode from it and
                        // Buffer.BlockCopy throws) left the loop through the SocketException-only catch below, which
                        // let it escape the thread: an unhandled exception on a thread ends the whole .NET process, so
                        // any stray or forged UDP packet to the login or gateway port took the server down.
                        try
                        {
                            OnMessage(remoteEP, data.ToArray()); // Emit a MessageEvent to subscribers.
                        }
                        catch (Exception e)
                        {
                            log.Warn($"Dropped a {bytesReceived}-byte datagram from {remoteEP} that failed to process: {e.Message}");
                        }
                    }
                }

                // Close Socket when connection has closed
                soUdp.Close();
            }
            catch (SocketException se)
            {
                log.Error("A Socket Exception has occurred!" + se.ToString());
            }
        }

        /// <summary>
        /// Sends the given <see cref="byte[]"/> to the target <see cref="EndPoint"/>.
        /// </summary>
        /// <param name="endPoint"></param>
        /// <param name="data"></param>
        public void SendBytes(EndPoint endPoint, byte[] data)
        {
            Socket sender = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            IPEndPoint localIpEndPoint = new IPEndPoint(_host, (int)_port);
            sender.ExclusiveAddressUse = false;
            sender.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            sender.Bind(localIpEndPoint);
            sender.SendTo(data, endPoint);
            sender.Close(); // Close the Socket so another may be opened.
        }

        /// <summary>
        /// Releases the <see cref="Socket"/> and closes the <see cref="Connection"/>.
        /// </summary>
        public void Shutdown()
        {
            connectionOpen = false;
        }
    }
}
