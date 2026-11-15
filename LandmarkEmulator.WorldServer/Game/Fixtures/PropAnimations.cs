namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    /// <summary>
    /// Moving props: doors swing, portcullises rise, shutters open, levers flip, fans spin. The client ships the moves
    /// as SimpleAnimationSets.txt (21 sets: 1 "Door Open/Close (+90y)", 3 "Portcullis Translate Up/Down (4.5y)", 14
    /// "Lever On/Off (+45y)"...) with their keyframes (SimpleAnimation.txt, SimpleAnimationFrames.txt; index 0 = open /
    /// on, 1 = close / off), but not which prop uses which set: the server says so.
    ///
    /// Packet: <see cref="UpdatePropInteractionState"/> 0xFD with behaviour 0 (simple animation; the layout is the
    /// model's): key = the set, the index as the value and as the previous value, the numbers [set, 0, 0, 0].
    /// </summary>
    public static partial class PropAnimations
    {
        public const uint Open = 0, Close = 1;

        private static readonly Dictionary<uint, uint> setByProp = new();

        /// <summary>The animation set for a prop by its name (0 = none).</summary>
        public static uint SetFor(uint propId)
        {
            lock (setByProp)
            {
                if (setByProp.TryGetValue(propId, out uint cached))
                    return cached;
                uint nameId = GameTables.PropDefs.GetEntry(propId)?.NameStringId ?? 0;
                string n = nameId != 0 ? Shared.GameTable.Text.TextManager.Instance.GetTextForId(nameId) ?? "" : "";
                bool Has(string word) => n.Contains(word, StringComparison.OrdinalIgnoreCase);
                uint set =
                    Has("Trap Door") ? 2u :
                    Has("Secret Door") ? 4u :
                    Has("Sliding Door") ? (Has("Right") ? 19u : 18u) :
                    Has("Portcullis") ? (Has("Dark Elf") || Has("DELF") ? 10u : 3u) :
                    Has("Door") ? (Has("Left") ? 7u : 1u) :
                    Has("Gate") ? (Has("Left") ? 13u : 12u) :
                    Has("Shutter") ? (Has("Bahama") ? 15u : Has("Right") ? 17u : 16u) :
                    Has("Lever") || Has("Switch") ? 14u :
                    Has("Fan") ? (Has("Slow") ? 6u : 5u) :
                    Has("Sliding Platform") ? 8u : 0u;
                setByProp[propId] = set;
                return set;
            }
        }

        /// <summary>Plays a prop's open (on) or close (off) move for one viewer. Nothing for props without a set.</summary>
        public static bool Send(Player session, uint propId, ulong guid, uint index)
        {
            uint set = SetFor(propId);
            if (set == 0)
                return false;
            session.Send(new UpdatePropInteractionState
            {
                Prop = guid,
                Behaviour = UpdatePropInteractionState.SimpleAnimation,
                Key = (int)set,
                Value = index,
                Previous = index,
                Numbers = { (int)set, 0, 0, 0 },
            });
            return true;
        }
    }
}
