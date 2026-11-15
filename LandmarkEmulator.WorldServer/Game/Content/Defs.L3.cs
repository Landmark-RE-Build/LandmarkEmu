// Defs.L3.cs: part of the static partial class Defs (main file: Defs.cs). The definition kinds the Fixtures lane (L3)
// moves from hard-coded tables to data/definitions in step S6 (fireworks, prop settings, ...), one Defs.X member per
// kind, read from the definition store as the main file's are (docs/refactor-plan.md, "Static data"). Owned by L3
// (pre-Phase-4 fixups); empty until the lane adds its first kind.

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class Defs
    {
        /// <summary>The 22 firework consumables (Game/Fixtures/Fireworks.cs).</summary>
        public static DefinitionSet<FireworkKind> FireworkKinds => DefinitionStore.Current<FireworkKind>();

        /// <summary>The drop-down settings of the prop settings window and their options (Game/Fixtures/PropSettings.cs).</summary>
        public static DefinitionSet<PropSettingDropDown> PropSettingDropDowns => DefinitionStore.Current<PropSettingDropDown>();

        /// <summary>The prop settings window's rows per prop kind (Game/Fixtures/PropSettings.cs).</summary>
        public static DefinitionSet<PropSettingRows> PropSettingRows => DefinitionStore.Current<PropSettingRows>();

        /// <summary>The placement packs that are moving platforms (Game/Fixtures/Props.Platforms.cs).</summary>
        public static DefinitionSet<MovingPlatformPack> MovingPlatformPacks => DefinitionStore.Current<MovingPlatformPack>();

        /// <summary>The moving platforms' moving parts and docks (Game/Fixtures/Props.Platforms.cs).</summary>
        public static DefinitionSet<MovingPlatformProp> MovingPlatformProps => DefinitionStore.Current<MovingPlatformProp>();
    }
}
