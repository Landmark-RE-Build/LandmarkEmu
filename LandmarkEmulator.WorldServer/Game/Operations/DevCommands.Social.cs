// DevCommands.Social.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Social group (the wiki's Social commands page, tools/wiki_reference.py). Social systems:
// system mail, the player's guild id, site rating votes.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// The rest of the dev command "ratevote"'s AddVote after the category and the item id, as the walk-on window's
        /// rate button sends it: two empty strings, the score 1.0 and a u64 0 (the server never reads them).
        /// </summary>
        private static readonly byte[] RateVoteTail =
        {
            0, 0, 0, 0,                 // str ""
            0, 0, 0, 0,                 // str ""
            0x00, 0x00, 0x80, 0x3F,     // f32 1.0
            0, 0, 0, 0, 0, 0, 0, 0,     // u64 0
        };

        /// <summary>
        /// Runs the line's command if it is one of the Social group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunSocial(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "sysmail":
                    // sysmail <subject>: a system mail to the player (new-mail notification test, L67).
                    foreach (Player session in targets)
                        Social.SocialServices.Service.SendSystemMail(session.PlayerGuid, "Test", parts.Length > 1 ? parts[1].Trim() : "Test mail",
                            "A test mail from the dev command.", 0, Array.Empty<(uint, uint)>());
                    break;
                case "ratevote":
                    // ratevote <claim id>: as the walk-on window's rate button (AddVote "Claims", the id).
                    foreach (Player session in targets)
                    {
                        var vote = new RatingAddVote { Category = "Claims", ItemId = parts[1], Tail = RateVoteTail };
                        // With a world-channel service linked the vote goes there, where the client's own likes
                        // are counted (RatingClientRequest, build step 6); otherwise the zone counts it.
                        if (WorldChannelLink.IsLinked)
                        {
                            ZonePacket packet = ZonePacket.Of(vote);
                            WorldChannelLink.Send(new LandmarkEmulator.Internal.WorldChannel.RatingClientRequest
                            {
                                ConnectionId = session.Link.ConnectionId, Character = session.PlayerGuid,
                                Packet = packet.Header.Concat(packet.Data).ToArray()
                            });
                        }
                        else
                            WorldChannelServices.WorldChannel.ClaimVote(session, vote);
                    }
                    break;
                case "guildof":
                    // guildof: the player's guild id (tests pass it to the guild window's Lua calls).
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName} guild {Social.SocialServices.GuildCache.GuildIdOf(session.PlayerGuid)}");
                    break;
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
