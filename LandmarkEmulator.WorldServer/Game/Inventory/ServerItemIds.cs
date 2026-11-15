// ServerItemIds.cs: the ids of item definitions the server makes itself (not in the live login list), for the code
// that hands them out or uses them. The definitions are in data/definitions/items (rewrite step S5 moved them there
// from the template-patching builder; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.WorldServer.Game.Inventory
{
    /// <summary>
    /// Ids of items the server makes (their records: <c>data/definitions/items/server.json</c>). The Crimson Parlor
    /// unlockers are live ids (<see cref="Unlockers"/>); fireworks, outfits, titles and Barren recipes keep their ids with
    /// their data (<see cref="Fireworks"/>, <see cref="Cosmetics"/>, <see cref="BarrenRecipes"/>).
    /// </summary>
    public static class ServerItemIds
    {

        /// <summary>
        /// Ids for items whose live id isn't known: ours, far above every dump id (largest 4524) so a later find of the
        /// real id can't collide. Same value as <see cref="Shared.Game.OwnedItemIds.Base"/>.
        /// </summary>
        public const uint OwnIdBase = LandmarkEmulator.Shared.Game.OwnedItemIds.Base;

        /// <summary>Build Site Expansion (TASKS 3.5, L86): ours, id unknown.</summary>
        public const uint BuildSiteExpansion = OwnIdBase + 1;

        /// <summary>
        /// Thank You Token (TASKS 3.11 / 4.7): name 577640 "Thank You Token", description 577641 "Thanks for being awesome!"
        /// [P texts]; goal objective 2209 "Thank You Tokens received from emptied Reward Chests" [P]. No live item id or icon
        /// is known (OPEN-LEADS L24): id ours, the Lumen record 1579 as template (a plain stackable), icon image set 1643
        /// icon_currency_sc (a coin) [I].
        /// </summary>
        public const uint ThankYouToken = OwnIdBase + 401;

        /// <summary>
        /// The trial key (29 Aug 2016, TASKS 3.12; trace/0695/agent-membership.md §3). Live's key was a code ("LandmarkTrial",
        /// entered on landmarkthegame.com) in an in-game letter (client texts 577594 "Invite your friends!" / 577595); the
        /// 0.695 client has no key item (not in the item dump, items_summary.tsv, or any text). Ours: an item in that letter.
        /// <see cref="TrialKey"/> is the sender's copy (tradeable: it can be mailed); mailing it turns it into
        /// <see cref="TrialKeyMailed"/> (NO_TRADE), so a key travels by mail once; using the mailed copy gives the
        /// recipient's account trial membership (<see cref="Membership"/>). Ids ours.
        /// </summary>
        public const uint TrialKey = OwnIdBase + 501, TrialKeyMailed = OwnIdBase + 502;

        /// <summary>
        /// Cosmetic pet figurines (28 Jul 2016 update, TASKS 3.10, trace/0695/spec-pets.md §2): ours, ids unknown (L24).
        /// None is in the live login list (gameData695/items_summary.tsv); the gaps 4499-4507 in the dump's id order are
        /// only candidates (spec §2 "Item ids are not known"), so the figurines get their own block OwnIdBase + 101..107
        /// (in the client's text order 577507..577538) until a real id turns up. <see cref="Pets"/> maps them to their pets.
        /// </summary>
        public const uint ShadowWolfFigurine = OwnIdBase + 101, StagFigurine = OwnIdBase + 102, CockatriceFigurine = OwnIdBase + 103,
            BunnyFigurine = OwnIdBase + 104, BeetleFigurine = OwnIdBase + 105, JackalopeFigurine = OwnIdBase + 106,
            LopEarBunnyFigurine = OwnIdBase + 107;
    }
}
