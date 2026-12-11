using LandmarkEmulator.Shared.Logging;
using NLog;
using System;
using System.Threading;

namespace LandmarkEmulator.Shared.Network
{
    /// <summary>
    /// Per-session SOE reliability counters rolled up on a fixed interval (default 60s).
    /// </summary>
    public sealed class SoeReliabilityStats
    {
        public const int DefaultReportIntervalMs = 60_000;

        private readonly int _reportIntervalMs;
        private long _periodStartUtcTicks = DateTime.UtcNow.Ticks;

        private int _outboundFirstSend;
        private int _outboundRtoResend;
        private int _outboundAcceleratedResend;
        private int _outboundForcedResend;
        private int _inboundAccepted;
        private int _inboundGapHeld;
        private int _inboundDuplicate;
        private int _inboundDroppedOutOfRange;
        private int _clientAck;
        private int _clientAckAll;
        private int _sendWindowPause;
        private int _lastAckDesyncRepair;
        private int _lastAckRepairUnderflow;

        public SoeReliabilityStats(int reportIntervalMs = DefaultReportIntervalMs)
        {
            _reportIntervalMs = reportIntervalMs > 0 ? reportIntervalMs : DefaultReportIntervalMs;
        }

        public void RecordOutboundFirstSend() => Interlocked.Increment(ref _outboundFirstSend);

        public void RecordOutboundRtoResend() => Interlocked.Increment(ref _outboundRtoResend);

        public void RecordOutboundAcceleratedResend() => Interlocked.Increment(ref _outboundAcceleratedResend);

        public void RecordOutboundForcedResend() => Interlocked.Increment(ref _outboundForcedResend);

        public void RecordInboundAccepted() => Interlocked.Increment(ref _inboundAccepted);

        public void RecordInboundGapHeld() => Interlocked.Increment(ref _inboundGapHeld);

        public void RecordInboundDuplicate() => Interlocked.Increment(ref _inboundDuplicate);

        public void RecordInboundDroppedOutOfRange() => Interlocked.Increment(ref _inboundDroppedOutOfRange);

        public void RecordClientAck() => Interlocked.Increment(ref _clientAck);

        public void RecordClientAckAll() => Interlocked.Increment(ref _clientAckAll);

        public void RecordSendWindowPause() => Interlocked.Increment(ref _sendWindowPause);

        public void RecordLastAckDesyncRepair() => Interlocked.Increment(ref _lastAckDesyncRepair);

        public void RecordLastAckRepairUnderflow() => Interlocked.Increment(ref _lastAckRepairUnderflow);

        /// <summary>
        /// Emit a period summary when the interval elapses. Call from the session tick thread.
        /// </summary>
        public void MaybeReport(GameSession session, ILogger log, bool force = false)
        {
            if (session == null)
                return;

            long now = DateTime.UtcNow.Ticks;
            long elapsedMs = (now - Interlocked.Read(ref _periodStartUtcTicks)) / TimeSpan.TicksPerMillisecond;
            if (!force && elapsedMs < _reportIntervalMs)
                return;

            int firstSend = Interlocked.Exchange(ref _outboundFirstSend, 0);
            int rto = Interlocked.Exchange(ref _outboundRtoResend, 0);
            int accelerated = Interlocked.Exchange(ref _outboundAcceleratedResend, 0);
            int forced = Interlocked.Exchange(ref _outboundForcedResend, 0);
            int inboundOk = Interlocked.Exchange(ref _inboundAccepted, 0);
            int inboundGap = Interlocked.Exchange(ref _inboundGapHeld, 0);
            int inboundDup = Interlocked.Exchange(ref _inboundDuplicate, 0);
            int inboundDrop = Interlocked.Exchange(ref _inboundDroppedOutOfRange, 0);
            int ack = Interlocked.Exchange(ref _clientAck, 0);
            int ackAll = Interlocked.Exchange(ref _clientAckAll, 0);
            int windowPause = Interlocked.Exchange(ref _sendWindowPause, 0);
            int lastAckDesync = Interlocked.Exchange(ref _lastAckDesyncRepair, 0);
            int lastAckUnderflow = Interlocked.Exchange(ref _lastAckRepairUnderflow, 0);

            Interlocked.Exchange(ref _periodStartUtcTicks, now);

            int periodMs = force ? (int)elapsedMs : _reportIntervalMs;
            int unacked = session.OutputUnackedCount;
            int ackPing = session.OutputAckPingMs;
            int rtoMs = session.OutputCurrentRtoMs;
            bool queued = session.HasQueuedDataPackets;

            DebugCategories.Debug(log, DebugCat.Network, () =>
                $"SOE compression (all sessions so far): {Interlocked.Read(ref Cryptography.SoeCompression.BytesIn)} bytes in, {Interlocked.Read(ref Cryptography.SoeCompression.BytesOut)} bytes out");
            DebugCategories.Debug(log, DebugCat.Network, () =>
                $"SOE reliability ({periodMs}ms): soeSession={session.SoeSessionId} backend={session.BackendSessionId} " +
                $"outFirstSend={firstSend} outRtoResend={rto} outAccelResend={accelerated} outForcedResend={forced} " +
                $"inAccepted={inboundOk} inGapHeld={inboundGap} inDuplicate={inboundDup} inDropped={inboundDrop} " +
                $"clientAck={ack} clientAckAll={ackAll} sendWindowPause={windowPause} " +
                $"lastAckDesyncRepair={lastAckDesync} lastAckRepairUnderflow={lastAckUnderflow} " +
                $"unackedNow={unacked} ackPingMs={ackPing} rtoMs={rtoMs} queuedData={queued}");
        }
    }
}
