// FirstTimeHelpPage.cs: the definition kind of the help pages the first-time events show (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data"). Data:
// data/definitions/progression/first-time-help-pages.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>first-time-help-pages</c>: the help page one first-time event (FirstTimeEventBase 0x6D) shows the first time,
    /// and where: the client's HelpPages/&lt;page&gt;.html at a window position, in a window size.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class FirstTimeHelpPage
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "first-time-help-pages";

        /// <summary>The first-time event id.</summary>
        public uint Id { get; set; }
        /// <summary>The help page (HelpPages/&lt;page&gt;.html).</summary>
        public string Page { get; set; }
        /// <summary>Where the window opens (TopL, Top, TopR, CenterL, Center, CenterR, BotL, Bot, BotR).</summary>
        public string Position { get; set; }
        /// <summary>The window size ("Large" 900×700, anything else 640×400).</summary>
        public string Size { get; set; }
        /// <summary>The event's name in the server's code and where the values come from.</summary>
        public string Note { get; set; }
    }
}
