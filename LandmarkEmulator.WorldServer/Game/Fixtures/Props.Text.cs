// Props.Text.cs: part of the partial class Props (main file: Props.cs).
//
// Sign, book and scroll text: storing the text a player writes (cleaned to the tags the 0.695 editor makes), the edit
// window's reply, and DisplayPropText to the players near a prop or a speaking story creature.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>Players this close (metres) to a prop see the text it displays.</summary>
        private const float TextDisplayRange = 60f;

        /// <summary>
        /// Shows a prop's text (Links "...Have this sign display the text."): PlayerUpdate 0x79
        /// <see cref="PlayerUpdateDisplayPropText"/> to the players near it (its modes and seconds are the model's).
        /// </summary>
        public static void DisplayText(ulong guid, uint mode, uint seconds)
        {
            PlacedProp prop = Find(guid);
            if (prop == null || string.IsNullOrEmpty(prop.Text))
                return;
            var at = new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
            DisplayTextBy(guid, prop.Zone, at, prop.Text, mode, seconds);
        }

        /// <summary>
        /// DisplayPropText with any speaker the client knows (a prop or a story creature: FUN_142f859b0 looks the second
        /// u64 up in the client's actor table) to the players near <paramref name="at"/>. A question (0.695, modes 4 / 5
        /// only: the bubble carries Yes / No) sends its <paramref name="questionId"/>, which comes back in
        /// PropPacketDialogResponse 0xED / 0x1D (trace/0695/plan-storytools-next.md section 0, item 4).
        /// </summary>
        /// <param name="creature">
        /// A story creature that should speak itself: players whose client has it as a full entity get the bubble over the
        /// creature (tested 2026-10-17, L96: a bubble spoken by a full kobold shows over its head); the others, whose
        /// client would show nothing for an entity it doesn't know as full, get it from <paramref name="speaker"/>.
        /// </param>
        public static void DisplayTextBy(ulong speaker, uint zone, Vector3 at, string text, uint mode, uint seconds, ulong questionId = 0,
            ulong creature = 0)
        {
            if (string.IsNullOrEmpty(text))
                return;
            ZonePacket body = ZonePacket.Of(WritePropText(speaker, text, mode, seconds, questionId));
            ZonePacket byCreature = creature == 0 ? null : ZonePacket.Of(WritePropText(creature, text, mode, seconds, questionId));
            // Not to players in the middle of a re-zone (anything sent with it can hang their client; docs/terrain.md).
            foreach (Player session in PlayerManager.InZone(zone))
                if (session.RezoneTarget == null && Vector3.Distance(session.Position, at) <= TextDisplayRange)
                    session.Send(byCreature != null && Creatures.IsFullFor(session, creature) ? byCreature : body);
        }

        /// <summary>
        /// DisplayPropText to one player (world NPC dialogue). Same speaker / creature rules as
        /// <see cref="DisplayTextBy"/>; Yes / No only when <paramref name="questionId"/> ≠ 0 and mode is 4 or 5, and
        /// the packet's speaker entity is in that client's full actor table (L96 / L30).
        /// </summary>
        public static void DisplayTextTo(Player session, ulong speaker, string text, uint mode, uint seconds,
            ulong questionId = 0, ulong creature = 0)
        {
            if (session == null || session.RezoneTarget != null || string.IsNullOrEmpty(text))
                return;
            PlayerUpdateDisplayPropText body = WritePropText(speaker, text, mode, seconds, questionId);
            PlayerUpdateDisplayPropText byCreature = creature == 0 ? null : WritePropText(creature, text, mode, seconds, questionId);
            session.Send(byCreature != null && Creatures.IsFullFor(session, creature) ? byCreature : body);
        }

        /// <summary>A placed text prop that has text: using it opens the text for the reader.</summary>
        public static bool IsReadable(ulong guid) => Find(guid) is PlacedProp p && p.Placed && textProps.Contains(p.PropId) && !string.IsNullOrEmpty(p.Text);

        /// <summary>
        /// Using a sign / book / scroll with text: DisplayPropText mode 1, the client's text window
        /// (HudStateManager:OnOpenTextDisplay, TextDisplayWidget) for the reader only. The editor's "Window (Char 4000)"
        /// is the same window; mode 1 has no other source in the client.
        /// </summary>
        public static void Read(Player reader, ulong guid)
        {
            PlacedProp prop = Find(guid);
            if (prop == null || string.IsNullOrEmpty(prop.Text))
                return;
            reader.Send(WritePropText(guid, prop.Text, 1, 0));
        }

        /// <summary>
        /// The DisplayPropText message. 0.695 adds a u64 before the prop and a bool at the end (the model's question id
        /// and question flag; the handler looks the prop up from the second u64 exactly as 0.589's FUN_142ee6ce0 does
        /// from its only one). Plain text: 0 and false.
        /// </summary>
        private static PlayerUpdateDisplayPropText WritePropText(ulong guid, string text, uint mode, uint seconds, ulong questionId = 0) => new()
        {
            QuestionId = questionId,
            Speaker = guid,
            Text = text,
            Mode = mode,
            Seconds = seconds,
            Question = questionId != 0,
        };

        /// <summary>Most visible characters in a prop's text (0.695 LargeTextInput.as 27: maxChars 512).</summary>
        private const int MaxVisibleText = 512;

        /// <summary>Hard cap on the stored text with its tags, in characters (ours).</summary>
        private const int MaxStoredText = 4096;

        /// <summary>
        /// A sign's / Story Node's text as the 0.695 editor sends it (LargeTextInput.as 106, 151, 239-259): HTML tags
        /// tokenised as <c>~[~TAG~]~</c>, and <c>~a~</c> / <c>~q~</c> standing for one character each. Kept as sent (the
        /// 0.695 bubble, chat and text window turn it back: SpeechBubbleWidget.as 90-95, ChatDocumentClass.as 331-336),
        /// except: tags other than P, B, I, U and FONT COLOR="#rrggbb" are dropped, and the text is cut at 512 visible
        /// characters (a tag cut off is dropped) and at <see cref="MaxStoredText"/> overall (TASKS 2.21).
        /// </summary>
        public static string StoryText(string text)
        {
            var output = new System.Text.StringBuilder();
            int visible = 0, i = 0;
            while (i < text.Length && output.Length < MaxStoredText)
            {
                if (text.AsSpan(i).StartsWith("~[~"))
                {
                    int end = text.IndexOf("~]~", i + 3, StringComparison.Ordinal);
                    if (end < 0)
                        break;                                  // an unfinished tag: drop the rest
                    string tag = text.Substring(i + 3, end - i - 3);
                    if (allowedTags.Contains(tag) || fontTag.IsMatch(tag))
                        output.Append(text, i, end + 3 - i);
                    i = end + 3;
                    continue;
                }
                if (visible >= MaxVisibleText)
                {
                    i++;
                    continue;                                   // keep reading: closing tags after the cut still count
                }
                if (text.AsSpan(i).StartsWith("~a~") || text.AsSpan(i).StartsWith("~q~"))
                {
                    output.Append(text, i, 3);
                    i += 3;
                }
                else
                    output.Append(text[i++]);
                visible++;
            }
            return output.ToString();
        }

        /// <summary>PropBase 0x13 UpdatePropText {u64 guid, string}: new sign text (the client filters profanity).</summary>
        public static void SetText(Player session, ulong guid, string text)
        {
            PlacedProp prop = Editable(session, guid);
            if (prop == null)
                return;
            text = StoryText(text ?? "");
            prop.Text = text;
            Persist(prop);
            // No reply: EditPropTextReply (0x15) always opens the editor (HudStateManager:OnOpenTextEdit), which the
            // player just closed with Save.
            // A sign that now has text can be read: flag it so nearby clients ask for its interaction info.
            if (IsReadable(guid))
                foreach (Player viewer in ViewersOf(prop))
                {
                    var flagging = new DynamicInteractionFlagging();
                    flagging.Guids.Add(guid);
                    viewer.EnqueueMessage(flagging);
                }
        }

        /// <summary>
        /// PropBase 0x14 EditPropTextRequest {u64 guid} → 0x15 <see cref="PropEditPropTextReply"/> with the prop's text.
        /// </summary>
        public static void SendText(Player session, ulong guid)
        {
            PlacedProp prop = Find(guid);
            if (prop == null)
                return;
            session.Send(new PropEditPropTextReply { Player = session.PlayerGuid, Prop = guid, Text = prop.Text });
        }
    }
}
