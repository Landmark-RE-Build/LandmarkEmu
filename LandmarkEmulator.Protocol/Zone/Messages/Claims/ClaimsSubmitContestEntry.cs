// Claims 0xF9 sub 0x41 (C→S): a site's entry into a build contest (rewrite Phase 5 wave D1, lane L8, the sub's owner;
// Game/Economy/Contests.cs and Game/WorldChannel/RemoteCommerceService.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SubmitContestEntry, ClaimsBase 0xF9 sub 0x41 (u8), C→S [P] (Lua EnterContest from the Contest window; builder
    /// FUN_142d30a60 → writer FUN_142d07b90): <c>{u64 site, str contest, u32 n × {u32 length, bytes} screenshots, u8}</c>.
    /// Answered with <see cref="ClaimsSubmitContestEntryResults"/> (0x18) by the commerce back end (Game/Economy/Contests
    /// in process, or the commerce service).
    /// <para>Lenient, as the server always read it: a body shorter than 12 bytes (the site and the contest's length) reads
    /// with <see cref="ZoneMessage.Truncated"/> set and is kept whole in the <see cref="Tail"/> (nothing is done with it).
    /// The site and the contest are read strictly (a contest longer than the body throws). The screenshots are optional:
    /// at most the first 8 are read, and a list that ends early keeps the screenshots read before the end. Everything
    /// after the screenshots the server reads (the client's trailing u8, screenshots past the eighth, the bytes of a list
    /// that ended early) is the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SubmitContestEntry, Direction.ToServer)]
    public sealed class ClaimsSubmitContestEntry : ZoneMessage
    {
        /// <summary>The most screenshots the server reads of one entry.</summary>
        public const int MaxScreenshots = 8;

        /// <summary>The site (claim id) entered.</summary>
        public ulong Site { get; set; }

        /// <summary>The contest's name (or key) as the client sent it.</summary>
        public string Contest { get; set; } = "";

        /// <summary>The screenshots read (at most <see cref="MaxScreenshots"/>), each the bytes the client sent.</summary>
        public List<byte[]> Screenshots { get; set; } = new();

        /// <summary>The bytes after the screenshots the server reads (see the class remarks).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The list's count as the client sent it (null: none read yet). Kept for <see cref="Write"/>.</summary>
        private uint? wireCount;

        /// <summary>The body ended before the list's count. Kept for <see cref="Write"/>.</summary>
        private bool countMissing;

        /// <summary>A screenshot length the body did not hold the bytes of (it ended the list). Kept for <see cref="Write"/>.</summary>
        private uint? danglingLength;

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 12)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Site = reader.ReadU64();
            Contest = reader.ReadStr();
            Screenshots = new List<byte[]>();
            wireCount = null;
            danglingLength = null;
            countMissing = !reader.TryReadU32(out uint n);
            if (!countMissing)
            {
                wireCount = n;
                // A screenshot whose length or bytes the body does not hold ends the list: the screenshots read before it
                // stay, as the old reader's try / catch kept what it had read.
                for (int i = 0; i < n && i < MaxScreenshots; i++)
                {
                    if (!reader.TryReadU32(out uint length))
                        break;
                    if (length > reader.BytesRemaining)
                    {
                        danglingLength = length;
                        break;
                    }
                    Screenshots.Add(reader.ReadBytes(length));
                }
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that; a body that ended in the list
            // writes back what Read consumed of it (the mirror of Read on a short body, docs/packets/recipe.md "Strict or
            // lenient").
            if (!Truncated)
            {
                writer.WriteU64(Site);
                writer.WriteStr(Contest);
                if (!countMissing)
                {
                    writer.WriteU32(wireCount ?? (uint)Screenshots.Count);
                    foreach (byte[] shot in Screenshots)
                    {
                        writer.WriteU32((uint)shot.Length);
                        writer.WriteBytes(shot);
                    }
                    if (danglingLength is uint length)
                        writer.WriteU32(length);
                }
            }
            writer.WriteBytes(Tail);
        }
    }
}
