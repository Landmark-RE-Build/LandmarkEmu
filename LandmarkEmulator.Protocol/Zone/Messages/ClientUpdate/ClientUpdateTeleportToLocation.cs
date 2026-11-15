// ClientUpdate 0x29 sub 0xC (S->C): a short move of the player (rewrite Phase 4 lane L11; written by hand in
// Game/World/Teleport.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientUpdatePacketTeleportToLocation, ClientUpdate 0x29 sub 0xC, S→C (client reader FUN_142b83d70, handler
    /// FUN_142d59f30, its one caller the ClientUpdate case 0xB of FUN_142cd9980) [P]. Layout: <c>{vec4 position, vec4
    /// facing, u8 movement version, bool wait screen, bool snap to ground, u64 teleporter, u32 ms}</c>. Moves the player
    /// in place (Game/World/Teleport.To): the client re-centres its terrain engine only when the destination is more than
    /// its VoxelFarm setting 0x2c55a58 away (default 80 m) or not loaded yet. It also clears the actor's teleport-pending
    /// bit (+0x1457 &amp; 0xf7) that the client's own teleport requests set, so every such request is answered with it
    /// (Game/World/TeleportRequests).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.TeleportToLocation, Direction.ToClient)]
    public sealed class ClientUpdateTeleportToLocation : ZoneMessage
    {
        /// <summary>+0x20 the position (local metres, w 1).</summary>
        public Vector4 Position { get; set; }
        /// <summary>
        /// +0x30 a forward DIRECTION, not a quaternion: the apply path (0x14332a000 → FUN_142ec1650) masks w off and
        /// normalises x / y / z as the actor's facing [P]. A zero vector makes the actor's rotation singular and the
        /// player's visibility boxes NaN (trace/0695/agent-visibility-analysis.md), so the server never sends one.
        /// </summary>
        public Vector4 Facing { get; set; }
        /// <summary>
        /// +0x40 the client's movement version (FUN_142d59f30 stores it at game +0x32560, the byte its movement bodies
        /// carry; ClientBeginZoning.MovementVersion) [P]: 1 as at login.
        /// </summary>
        public byte MovementVersion { get; set; } = ClientBeginZoning.LiveMovementVersion;
        /// <summary>
        /// +0x41 "loading screen": the client stores the new position first (FUN_142d5ce80) and waits in
        /// cClientRunStateWaitForTeleport (state 0x13, "Waiting for Teleport...") until its world is ready there.
        /// </summary>
        public bool WaitScreen { get; set; }
        /// <summary>+0x42 the client puts the player on the terrain at x / z (FUN_142cc0ba0).</summary>
        public bool SnapToGround { get; set; }
        /// <summary>
        /// +0x48 a teleporter prop guid the client must not fire for <see cref="IgnoreMs"/> after the move (FUN_143325060:
        /// guid → now + u32 on the client's timeGetTime clock; checked by the teleporter's enter FUN_1436db8b0 and state
        /// machine FUN_1436db650 through FUN_1433286b0) [P]; 0 = none.
        /// </summary>
        public ulong IgnoreTeleporter { get; set; }
        /// <summary>+0x50 how long, in milliseconds.</summary>
        public uint IgnoreMs { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Position = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Facing = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            MovementVersion = reader.ReadU8();
            WaitScreen = reader.ReadBool();
            SnapToGround = reader.ReadBool();
            IgnoreTeleporter = reader.ReadU64();
            IgnoreMs = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.Write(Position);
            writer.Write(Facing);
            writer.WriteU8(MovementVersion);
            writer.WriteBool(WaitScreen);
            writer.WriteBool(SnapToGround);
            writer.WriteU64(IgnoreTeleporter);
            writer.WriteU32(IgnoreMs);
        }
    }
}
