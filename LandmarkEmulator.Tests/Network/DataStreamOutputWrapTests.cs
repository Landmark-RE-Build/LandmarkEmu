using LandmarkEmulator.Shared.Network;
using System.Collections.Generic;
using Xunit;

namespace LandmarkEmulator.Tests.Network
{
    /// <summary>
    /// Playtesters lose reliable delivery after 30+ minutes of play: about 65,536 reliable packets in, the 16-bit
    /// sequence wraps and the client's acks stopped being accepted, so LastAck froze, the send window filled and the
    /// session stalled. These push more than one full sequence space through pack, send and ack with no fault injected.
    /// </summary>
    public class DataStreamOutputWrapTests
    {
        private const int PacketsToPush = 70_000;

        private static DataStreamOutput NewStream(List<ushort> firstSends)
        {
            var stream = new DataStreamOutput(null);
            stream.SetEncryption(false);
            stream.SetFragmentSize(400);
            stream.OnData += (sequence, packet, wasOutOfOrder) =>
            {
                if (!wasOutOfOrder)
                    firstSends.Add(sequence);
            };
            return stream;
        }

        private static void PackBatch(DataStreamOutput stream, List<ushort> firstSends, int batch)
        {
            firstSends.Clear();
            for (int i = 0; i < batch; i++)
                stream.PackData(new byte[] { 1, 2, 3 });

            foreach (ushort sequence in firstSends)
                stream.NotifySent(sequence);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(7)]
        [InlineData(100)]
        public void AckAll_AcrossTheSequenceWrap_KeepsLastAckMoving(int batch)
        {
            var firstSends = new List<ushort>();
            DataStreamOutput stream = NewStream(firstSends);

            for (int packed = 0; packed < PacketsToPush; packed += batch)
            {
                PackBatch(stream, firstSends, batch);
                ushort last = firstSends[firstSends.Count - 1];

                stream.HandleAckAll(last);

                Assert.Equal<ushort?>(last, stream.LastAck, $"AckAll({last}) was rejected after {packed + batch} packets");
                Assert.Equal(0, stream.UnackedCount);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(5)]
        public void Ack_AcrossTheSequenceWrap_InOrderAndReversed_KeepsLastAckMoving(int batch)
        {
            var firstSends = new List<ushort>();
            DataStreamOutput stream = NewStream(firstSends);

            int round = 0;
            for (int packed = 0; packed < PacketsToPush; packed += batch, round++)
            {
                PackBatch(stream, firstSends, batch);
                ushort last = firstSends[firstSends.Count - 1];

                if (round % 2 == 0)
                {
                    foreach (ushort sequence in firstSends)
                        stream.HandleAck(sequence);
                }
                else
                {
                    for (int i = firstSends.Count - 1; i >= 0; i--)
                        stream.HandleAck(firstSends[i]);
                }

                Assert.Equal<ushort?>(last, stream.LastAck, $"Ack of the batch ending at {last} was rejected after {packed + batch} packets");
                Assert.Equal(0, stream.UnackedCount);
            }
        }
    }
}
