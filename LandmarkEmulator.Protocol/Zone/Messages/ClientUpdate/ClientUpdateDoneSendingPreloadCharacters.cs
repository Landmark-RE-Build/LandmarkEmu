// ClientUpdate 0x29 sub 0x1B (S→C): the preload characters are all sent (rewrite Phase 4 lane L12; a legacy-form model
// on the ClientUpdateDoneSendingPreloadCharacters opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientUpdate DoneSendingPreloadCharacters (S→C, 0x29 sub 0x1B): the characters the client should know before
    /// entering have all been sent. Layout <c>{bool wait for load}</c> (0.695 reader FUN_142c48880 → +0x18) [P]. Sent by
    /// Game/Sessions/ZoneIn at the first ClientIsReady and at the end of every re-zone (one of the three flags
    /// WaitForConfirmationPacket waits on).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.DoneSendingPreloadCharacters, Direction.ToClient)]
    public sealed class ClientUpdateDoneSendingPreloadCharacters : ZoneMessage
    {
        /// <summary>
        /// True: the client marks every entity it holds as required (FUN_142cd9980 case 0x1A → FUN_142f86f80 sets entity
        /// +0x1458 bit 4) and keeps the loading screen until each is loaded (WaitForWorldReady's RequiredCharactersLoaded,
        /// FUN_142f86ee0: entity vtable +0x4f8) [P]. The server sends false.
        /// </summary>
        public bool WaitForLoad { get; set; }

        public override void Read(GamePacketReader reader) => WaitForLoad = reader.ReadBool();

        public override void Write(GamePacketWriter writer) => writer.WriteBool(WaitForLoad);
    }
}
