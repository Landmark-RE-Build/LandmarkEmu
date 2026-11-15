// Test seams (docs/refactor-plan.md, Part 1 step P0a): internal accessors over private state of WorldSession
// that the tests read or replace. The test assembly sees internal members (InternalsVisibleTo in
// LandmarkEmulator.WorldServer.csproj).
//
// Why they exist: the tests used to reach this state by reflection, with the member name as a string. The server
// rework moves and renames such members, and a string lookup then fails only when the test runs. With these accessors
// the tests name the member at compile time: a step that moves the field re-points the accessor (one line here), or
// the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its field); game code never calls them.
// Adding them changed no existing method (checked with tools/refactor/IlCompare).

namespace LandmarkEmulator.WorldServer.Network
{
    public partial class WorldSession
    {
        /// <summary>The character record this session plays (<see cref="Player.Character"/>); tests set it instead of a login.</summary>
        internal CharacterModel CharacterForTests { get => Player.Character; set => Player.Character = value; }

        /// <summary>The latest position from the PositionUpdate channel (the Player's <c>lastPosition</c>; null until the first one).</summary>
        internal Vector3? LastPositionForTests { get => Player.lastPosition; set => Player.lastPosition = value; }

        /// <summary>Other players' movement waiting for the next Flush, keyed by (transient id, update type): the very object the session locks.</summary>
        internal Dictionary<(uint, byte), byte[]> PendingMovementForTests => pendingMovement;

        /// <summary>Raw developer packets waiting for the next Flush (<see cref="SendRaw"/>).</summary>
        internal System.Collections.Concurrent.ConcurrentQueue<byte[]> RawPacketsForTests => rawPackets;

        /// <summary>The zone packet queue (<see cref="EnqueueMessage(IWritable)"/>), which tests empty to see what was queued.</summary>
        internal System.Collections.Concurrent.ConcurrentQueue<ZonePacket> OutgoingPacketsForTests => outgoingPackets;

        /// <summary>The lock around the session's event queue (<c>eventLock</c>): take it before reading <see cref="EventsForTests"/>.</summary>
        internal object EventLockForTests => eventLock;

        /// <summary>
        /// The events waiting for the next Flush (<see cref="EnqueueEvent"/>; read under <see cref="EventLockForTests"/>):
        /// the sub-sweep golden waits until each can run, so answers queued behind thread-pool work are recorded the
        /// same way on every run.
        /// </summary>
        internal Queue<Shared.Game.Events.IEvent> EventsForTests => events;

        /// <summary>Sets <see cref="Player.PlayerGuid"/> (a login sets it from the character).</summary>
        internal void SetPlayerGuidForTests(ulong value) => Player.PlayerGuid = value;

        /// <summary>Sets <see cref="Player.Inventory"/> (a login builds it from the character).</summary>
        internal void SetInventoryForTests(Game.Inventory.Inventory value) => Player.Inventory = value;

        /// <summary>Sets <see cref="Player.FreeBuildAtLogin"/> (a login copies it from the client's request).</summary>
        internal void SetFreeBuildAtLoginForTests(bool? value) => Player.FreeBuildAtLogin = value;
    }
}
