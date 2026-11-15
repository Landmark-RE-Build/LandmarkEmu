// PropSettingKinds.cs: the definition kinds of the prop settings window's server-side tables (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/fixtures/prop-setting-drop-downs.json, prop-setting-rows.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>prop-setting-drop-downs</c>: a setting of the prop settings window that is a drop-down (Game/Fixtures/
    /// PropSettings.cs, EditSettingsReply's drop-down list): its EditableProperties key string and its options, in the
    /// order the window lists them (the first is the default unless the server names another).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Key))]
    public sealed class PropSettingDropDown
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "prop-setting-drop-downs";

        /// <summary>The setting's key string (EditableProperties.txt), e.g. <c>npc_mood_setting</c>.</summary>
        public string Key { get; set; }
        /// <summary>The options in the window's order.</summary>
        public List<PropSettingOption> Options { get; set; } = new();
    }

    /// <summary>One option of a <see cref="PropSettingDropDown"/>: its label text id (0: the server's own label) and the
    /// value it stands for.</summary>
    public sealed class PropSettingOption
    {
        public uint Text { get; set; }
        public uint Value { get; set; }
    }

    /// <summary>
    /// <c>prop-setting-rows</c>: the EditableProperties.txt rows the prop settings window offers for one prop kind
    /// (Game/Fixtures/PropSettings.SettingsOf), in the window's order. <see cref="Key"/> is a prop id (decimal digits) or
    /// a story-tool kind name (<c>spawner</c> for every creature spawner, <c>flinger</c>, <c>platform</c>); a prop's own
    /// row wins over its kind's.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Key))]
    public sealed class PropSettingRows
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "prop-setting-rows";

        /// <summary>A prop id in decimal digits, or a kind name.</summary>
        public string Key { get; set; }
        /// <summary>The EditableProperties.txt row ids, in the window's order.</summary>
        public List<uint> Rows { get; set; } = new();
    }
}
