// ItemKinds.cs: the definition kind of the item definitions sent to the client (rewrite step S3; docs/refactor-plan.md,
// "Static data"). The wire record lives in Protocol (Zone/Records/Definitions/Items/), so the kind is declared here.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>items</c>: every item definition of the CommandBase 0x4B login list, one <see cref="ItemDefinitionRecord"/>
    /// per entry, keyed by its id, in wire order (the files in the manifest's order: the captured list first, then the
    /// items the server makes itself). The LZ4 blocks the live server sent are not part of the JSON: they are kept beside
    /// it in <see cref="ItemBlockCacheFile.FileName"/>, so an unchanged captured record goes out byte for byte.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(ItemDefinitionRecord), Key = nameof(ItemDefinitionRecord.Id))]
    public static class ItemsKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "items";

        /// <summary>The file of the captured list (from the 44-CommandBase dump).</summary>
        public const string CapturedFile = "items/captured.json";
    }
}
