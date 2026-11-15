// Player.Movement.cs: part of the partial class Player (main file: Player.cs).
//
// Where the player is and how it moves: position, rotation, facing, velocity and the movement state, and the movement
// updates the client sends on its PositionUpdate channel (ApplyMovement). Moved from WorldSession.Character.cs (the
// state; the two position fields in step P3a, the rest in step P3b) and WorldSession.Network.cs (the receive path,
// step P3b; docs/refactor-plan.md "The Player entity").

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        // The latest position and rotation from the PositionUpdate channel (saved by SavePosition, Player.Persistence.cs).
        // lastPosition is internal for the session's test seams (WorldSession.TestSeams.cs).
        internal Vector3? lastPosition;
        private Quaternion? lastRotation;

        /// <summary>Which way the player faces (latest movement update, else the saved rotation).</summary>
        public Quaternion Facing => lastRotation ?? (currentCharacter == null ? Quaternion.Identity
            : new Quaternion(currentCharacter.RotationX, currentCharacter.RotationY, currentCharacter.RotationZ, currentCharacter.RotationW));

        /// <summary>The movement state word of the newest type 0 / 1 body (<see cref="MovementFrame.TryReadState"/>).</summary>
        public uint MovementState { get; private set; }

        /// <summary>The newest full (type 0) movement body this client sent (dev: a template for NPC movement).</summary>
        public byte[] LastFullMovement { get; private set; }

        /// <summary>
        /// The velocity of the newest movement update that carried one (type 0 / 2, m/s, local frame) and when it came.
        /// A client sends movement only while it moves, so an old one means the player stands still.
        /// </summary>
        public Vector3 LastVelocity { get; private set; }
        public DateTime LastVelocityAt { get; private set; }

        /// <summary>
        /// Where the player is now (latest movement update, else the saved position).
        /// </summary>
        public Vector3 Position => lastPosition ?? new Vector3(currentCharacter.PositionX, currentCharacter.PositionY, currentCharacter.PositionZ);

        // A position arrived since the last save (TickAfterSend and SavePosition read it).
        private bool positionDirty;

        /// <summary>
        /// A movement update from the client's PositionUpdate channel (rewrite step P3b: the branch of WorldSession.Receive
        /// that read it, moved here with the same statements in the same order, B10): the newest full body, velocity and
        /// movement state, the position and rotation (positions from before a teleport's arrival are ignored), the
        /// systems that follow the player's movement, the re-attach re-zone, entering the world, and the relay to the
        /// other players last. The frame stays the client's array throughout (<see cref="MovementFrame"/>, step W3.3): the
        /// one copy is its remote-frame version for the relay.
        /// </summary>
        public void ApplyMovement(MovementFrame frame)
        {
            byte[] data = frame.Bytes;
            // Movement packets aren't zone messages; only position and rotation are used so far.
            if (data.Length > 0 && data[0] == 0x00)
                LastFullMovement = data;
            if (frame.TryReadVelocity(out Vector3 velocity))
            {
                LastVelocity = velocity;
                LastVelocityAt = GameClock.UtcNow;
            }
            // L121: log each change of the movement state word (which bits mean jumping / falling).
            if (frame.TryReadState(out uint moveState) && moveState != MovementState)
            {
                log.Debug($"{CharacterName}: movement state 0x{MovementState:X} -> 0x{moveState:X} (type {data[0]}, vy {LastVelocity.Y:F1})");
                // The client's own /sit (and its end by moving / jumping / RequestAnimationSelection): relayed in
                // this movement to the other clients, which sit / stand the character by it (Game.Characters.Emotes).
                if (((moveState ^ MovementState) & MovementFrame.SittingState) != 0)
                    log.Info($"{CharacterName}: {((moveState & MovementFrame.SittingState) != 0 ? "sits down" : "stands up")} (movement state bit 0x{MovementFrame.SittingState:X}).");
                MovementState = moveState;
            }
            Game.World.SafeEject.Moved(this);   // a launched player who has landed: entity state bit 26 cleared
            if (frame.TryRead(out Vector3? position, out Quaternion? rotation))
            {
                // While arriving from a teleport, positions from before the client processed it are ignored; the
                // first one at the destination ends the arrival.
                if (position.HasValue && IsArriving)
                {
                    if (Vector3.Distance(position.Value, arrivalTarget) > ArrivalRadius)
                        position = null;
                    else
                        arrivingUntil = null;
                }
                if (position.HasValue)
                {
                    lastPosition = position;
                    Game.Progression.Achievements.Moved(this, position.Value);
                    Game.Characters.Emotes.Moved(this, position.Value);
                    Game.Characters.EmoteHolster.Moved(this, position.Value);
                    // The first seconds after a cavern trip: a fall through the world is brought back (bug 2026-10-18).
                    Game.World.CavernArrivalGuard.Moved(this, position.Value);
                }
                if (rotation.HasValue)
                    lastRotation = rotation;
                positionDirty = lastPosition.HasValue;
                if (reattachRezoneDue != null && lastPosition.HasValue)
                    ReattachRezone();
            }
            movementIn.Mark(CharacterName);
            // Converted once here rather than per recipient.
            MovementFrame remote = frame.ToRemote(WorldFrame.RemoteOffset);
            if (remote.Length > 0 && remote.Bytes[0] == 0x00)
                lastFullMovement = remote.Bytes;
            if (WorldReady && lastPosition.HasValue)
                Game.Sessions.PlayerManager.Enter(this);
            Game.Sessions.PlayerManager.RelayMovement(this, remote);
        }
    }
}
