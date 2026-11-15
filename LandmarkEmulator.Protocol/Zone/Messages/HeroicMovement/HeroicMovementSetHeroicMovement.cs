// HeroicMovement 0x105 sub 2: heroic movement on or off (rewrite Phase 4 lane L9; the legacy HeroicMovementRequest read
// it before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// HeroicMovementSetHeroicMovement (the client's SetHeroicMovement), 0x105 sub 2, both directions [P]. Layout:
    /// <c>{u64 entity, bool on}</c>. The receiver's animation network shows HeroicMovementActivated / Deactivated
    /// (FUN_142ec2740, which returns when the bit is unchanged). The server relays on to the viewers in range (who are
    /// remembered) and off to them and to every viewer shown it on (Game/Combat/HeroicMovement.cs), always as 1 or 0.
    /// <para>Both directions, one layout: the client sends it with its own guid (the writer FUN_142e5eaf0 takes the entity
    /// from the same getter, character +0x278, that the receiving side FUN_142cdc570 compares to skip packets about
    /// itself [P]); the server relays it to the viewers with the sender's guid (Game/Combat/HeroicMovement.cs). Header
    /// reader 0.695 FUN_142c1fd70. The entity is read strictly: a packet too short for it is dropped, as before.</para>
    /// <para>Lenient after the entity, as the server always read it: a packet without the bool sets
    /// <see cref="ZoneMessage.Truncated"/> and is ignored; bytes after the bool, never read, are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.HeroicMovement, HeroicMovementSub.TypeSetHeroicMovement, Direction.Both)]
    public sealed class HeroicMovementSetHeroicMovement : ZoneMessage
    {
        /// <summary>The moving character: the sender's own guid (C→S), the subject's (S→C).</summary>
        public ulong Entity { get; set; }

        /// <summary>The bool's byte as it came (any value but 0 is on).</summary>
        public byte Value { get; set; }

        /// <summary>Heroic movement on.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public bool On
        {
            get => Value != 0;
            set => Value = value ? (byte)1 : (byte)0;
        }

        /// <summary>The bytes after the bool, never read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Entity = reader.ReadU64();
            if (!reader.TryReadU8(out byte value))
                Truncated = true;
            Value = value;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Entity);
            if (!Truncated)
                writer.WriteU8(Value);
            writer.WriteBytes(Tail);
        }
    }
}
