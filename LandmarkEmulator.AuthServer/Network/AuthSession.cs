using LandmarkEmulator.AuthServer.Network.Message;
using LandmarkEmulator.AuthServer.Network.Packets;
using LandmarkEmulator.Database.Auth.Model;
using LandmarkEmulator.Database.Character.Model;
using LandmarkEmulator.Shared.Network;
using LandmarkEmulator.Shared.Network.Message;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;

using LandmarkEmulator.Shared.Logging;
namespace LandmarkEmulator.AuthServer.Network
{
    public class AuthSession : GameSession
    {
        public AccountModel Account { get; private set; }
        public List<CharacterModel> Characters { get; } = new();

        /// <summary>
        /// Concurrent: handlers answering at once (server list, name check, refusals) enqueue on the UDP receive thread
        /// while the tick drains it (<see cref="OnProcessPackets"/>). A plain Queue raced there: a lost or doubled
        /// _size could drop a reply or dequeue an empty slot (null packet) on the tick.
        /// </summary>
        private readonly ConcurrentQueue<AuthPacket> outgoingPackets = new();

        public AuthSession() : base(AuthServer.EncryptionKey)
        {
        }

        /// <summary>
        /// Initialise an <see cref="AuthSession"/> from an existing <see cref="AccountModel"/>.
        /// </summary>
        public void Initialise(AccountModel model)
        {
            if (Account != null)
                throw new InvalidOperationException();

            Account = model;
        }

        public override void OnAccept(EndPoint ep)
        {
            base.OnAccept(ep);
        }

        protected override void OnGamePacket(ushort sequence, byte[] data)
        {
            base.OnGamePacket(sequence, data);
            
            var packet = new AuthPacket(data);
            HandleAuthPacket(packet);
        }

        protected override void OnProcessPackets()
        {
            while (CanProcessPackets && outgoingPackets.TryDequeue(out AuthPacket packet))
                SendPacket(packet);
        }

        private void HandleAuthPacket(AuthPacket packet)
        {
            IReadable message = AuthMessageManager.Instance.GetAuthMessage(packet.Opcode, ProtocolVersion);
            if (message == null)
            {
                log.Warn($"Received unknown Auth packet {packet.Opcode:X} : {BitConverter.ToString(packet.Data)}");
                return;
            }

            AuthMessageHandlerDelegate handlerInfo = AuthMessageManager.Instance.GetGameMessageHandler(packet.Opcode, ProtocolVersion);
            if (handlerInfo == null)
            {
                log.Warn($"Received unhandled Auth packet {packet.Opcode}(0x{packet.Opcode:X}).");
                return;
            }

            DebugCategories.Debug(log, DebugCat.Network, () => $"Received packet {packet.Opcode}(0x{packet.Opcode:X})");

            var reader = new GamePacketReader(packet.Data);

            message.Read(reader);
            if (reader.BytesRemaining > 0)
            {
                log.Warn($"Failed to read entire contents of Auth packet {packet.Opcode} ({reader.BytesRemaining} bytes remaining): {BitConverter.ToString(reader.GetRemainingData())}");
                DebugCategories.Debug(log, DebugCat.Network, () => $"Full {packet.Opcode} payload: {BitConverter.ToString(packet.Data)}");
            }

            try
            {
                handlerInfo.Invoke(this, message);
            }
            catch (InvalidPacketValueException exception)
            {
                log.Error(exception);
                OnDisconnect();
            }
            catch (Exception exception)
            {
                log.Error(exception);
            }
        }

        private void SendPacket(AuthPacket packet)
        {
            List<byte> data = new();
            var writer = new GamePacketWriter(data);

            writer.Write((byte)packet.Opcode);
            writer.WriteBytes(packet.Data);

            DebugCategories.Debug(log, DebugCat.Network, () => $"Sending packet {packet.Opcode}(0x{packet.Opcode:X})");

            PackAndSend(data.ToArray());
        }

        public void EnqueueMessage(IWritable message)
        {
            if (!AuthMessageManager.Instance.GetOpcode(message, out AuthMessageOpcode opcode))
            {
                log.Warn("Failed to send message with no attribute!");
                return;
            }

            outgoingPackets.Enqueue(new AuthPacket(opcode, message));
        }
    }
}
