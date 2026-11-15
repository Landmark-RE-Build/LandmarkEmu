// CharacterCustomization 0x11C sub 1 (C→S): PlayerSet, the Parlor's purchase (rewrite Phase 4 lane L10, the per-family
// recipe in docs/packets/recipe.md; read by hand in Game/Characters/Barbershop.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerSet, CharacterCustomizationBase 0x11C sub 1, C→S (built in FUN_142ffeec0; captured; 0.695 writer
    /// FUN_1430a0530): the whole new look, the same fields character creation stores. Layout: <c>{u32 1, u64 character,
    /// u32 n × {u32 slot, u32 option, u32 tint}, u32 skin tint, str, u32 race, u32 gender}</c>; 0.695 appends u32 new
    /// base-actor id and u32 0, which the server does not read (<see cref="Tail"/>; using the base actor is the 0.695
    /// Parlor work, trace/0695/functions-695.md B4 / B5). Handled by Game.Characters.Barbershop.PlayerSet.
    /// <para>Read as the server always read it: a slot count above <see cref="MaxSlots"/> ends the read there
    /// (<see cref="SlotsTruncated"/>; the purchase is refused, the rest of the body is the Tail); the string is read only
    /// while four bytes are left, race and gender only while eight are left after it (<see cref="TextTruncated"/>, <see cref="RaceTruncated"/>; a
    /// 0.589-style body without them keeps the character's race and gender). Anything else short throws.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.CharacterCustomization, 0x1, Direction.ToServer)]
    public sealed class CharacterCustomizationPlayerSet : ZoneMessage
    {
        /// <summary>More slots than this and the server refuses the purchase without reading them.</summary>
        public const uint MaxSlots = 16;

        /// <summary>The first u32 (1 from the client).</summary>
        public uint Unknown0 { get; set; } = 1;
        /// <summary>The character whose look this is (must be the sender's).</summary>
        public ulong Character { get; set; }
        /// <summary>The slot count the body gave, when it was above <see cref="MaxSlots"/> (else the slots' count).</summary>
        public uint SlotCount { get; set; }
        public List<CustomizationSlot> Slots { get; set; } = new();
        /// <summary>The slot count was above <see cref="MaxSlots"/>: nothing after it was read.</summary>
        public bool SlotsTruncated { get; set; }
        public uint SkinTint { get; set; }
        /// <summary>The customization data's string.</summary>
        public string Text { get; set; } = "";
        /// <summary>The body ended within four bytes after the skin tint: no string, race or gender.</summary>
        public bool TextTruncated { get; set; }
        /// <summary>The new race.</summary>
        public uint Race { get; set; }
        /// <summary>The new gender.</summary>
        public uint Gender { get; set; }
        /// <summary>The body ended within eight bytes after the string: no race or gender (the character keeps its own).</summary>
        public bool RaceTruncated { get; set; }
        /// <summary>The bytes after the gender (0.695: the new base actor, u32 0), or after a refused slot count.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Character = reader.ReadU64();
            SlotCount = reader.ReadU32();
            if (SlotCount > MaxSlots)
            {
                SlotsTruncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            for (uint i = 0; i < SlotCount; i++)
                Slots.Add(new CustomizationSlot { Slot = reader.ReadU32(), Option = reader.ReadU32(), Tint = reader.ReadU32() });
            SkinTint = reader.ReadU32();
            TextTruncated = RaceTruncated = true;
            if (reader.BytesRemaining >= 4)
            {
                Text = reader.ReadStr();
                TextTruncated = false;
                if (reader.BytesRemaining >= 8)
                {
                    Race = reader.ReadU32();
                    Gender = reader.ReadU32();
                    RaceTruncated = false;
                }
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU64(Character);
            if (SlotsTruncated)
            {
                // A refused slot count: the count and the bytes after it, as Read took them.
                writer.WriteU32(SlotCount);
                writer.WriteBytes(Tail);
                return;
            }
            writer.WriteU32((uint)Slots.Count);
            foreach (CustomizationSlot slot in Slots)
            {
                writer.WriteU32(slot.Slot);
                writer.WriteU32(slot.Option);
                writer.WriteU32(slot.Tint);
            }
            writer.WriteU32(SkinTint);
            // A short body: only the fields Read found (docs/packets/recipe.md "Strict or lenient").
            if (!TextTruncated)
            {
                writer.WriteStr(Text);
                if (!RaceTruncated)
                {
                    writer.WriteU32(Race);
                    writer.WriteU32(Gender);
                }
            }
            writer.WriteBytes(Tail);
        }
    }

    /// <summary>One slot of a look: <c>{u32 slot, u32 option, u32 tint}</c>.</summary>
    public sealed class CustomizationSlot
    {
        public uint Slot { get; set; }
        public uint Option { get; set; }
        public uint Tint { get; set; }
    }
}
