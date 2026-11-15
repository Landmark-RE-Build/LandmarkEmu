namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// A nested record of a zone packet body: a block of fields that appears inside one or more messages
    /// (<c>NameBlock</c>, an inventory item, an achievement, a stat, a character attachment, the 0x4B item definition
    /// record ...). Rewrite plan: docs/refactor-plan.md, "Packet models" (the contract is in the M4 skeleton so the
    /// definition codecs and the packet models can be written against it in parallel).
    ///
    /// The contract, binding for every implementation:
    /// <list type="bullet">
    ///   <item>A record has <b>no</b> <c>[ZoneMessage]</c> attribute and no opcode: it is only ever read and written as
    ///     part of a message (or of another record), through the reader / writer it is given.</item>
    ///   <item><see cref="IReadable.Read"/> and <see cref="IWritable.Write"/> are mirror images: writing back a record
    ///     that was read gives the same bytes. Fields the server always writes as a constant are properties with that
    ///     default, not literals in <c>Write</c>.</item>
    ///   <item>Plain data only: primitives, strings, vectors / quaternions, enums, lists and other records. A record
    ///     never calls game code; mapping from game state is done by the game module.</item>
    ///   <item>Unknown fields keep their place and are named by what is known (<c>Unknown84</c>); an undecoded tail is
    ///     kept as bytes with a pointer to the open lead. Short-body tolerance is explicit (lenient read helpers), never
    ///     a silent catch.</item>
    ///   <item>An implementation has a public parameterless constructor, so generic readers can create it
    ///     (<c>r.Read&lt;T&gt;() where T : IZoneRecord, new()</c>).</item>
    /// </list>
    /// Records shared by several families live in <c>Zone/Records/</c>; a record used by one family lives next to that
    /// family's messages.
    /// </summary>
    public interface IZoneRecord : IReadable, IWritable
    {
    }
}
