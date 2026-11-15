namespace LandmarkEmulator.WorldServer.Game.ClientUi
{
    /// <summary>
    /// The client's own system lines: ShowSystemMessage 0x69 (the model, LandmarkEmulator.Protocol, has the layout and the
    /// client's reader). The client localizes the line itself — the key (CodeStringMappings) or else the id — fills
    /// [*name*] placeholders from the parameters and shows it through the same sink its own system lines use.
    /// </summary>
    public static class SystemMessages
    {
        /// <summary>Shows client text <paramref name="textId"/> with [*name*] parameters filled from <paramref name="parameters"/>.</summary>
        public static void Show(Player session, uint textId, params (string Name, string Value)[] parameters)
            => Send(session, textId, "", parameters);

        /// <summary>Shows the client text named <paramref name="key"/> (a CodeStringMappings key).</summary>
        public static void ShowKey(Player session, string key, params (string Name, string Value)[] parameters)
            => Send(session, 0, key, parameters);

        private static void Send(Player session, uint textId, string key, (string Name, string Value)[] parameters)
            => session.Send(ShowSystemMessage.Of(textId, key, parameters));
    }
}
