// Recipe 0x42 sub 0x2 (S→C): the answer to a crafting start (rewrite Phase 4 lane L5; written by hand in Game/Production/Crafting before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeStartResponsePacket, Recipe 0x42 sub 2, S→C (the client's Crafting packet handler, case 2: the
    /// message goes to the chat print path through 0.695 FUN_142f39150, a failure resets the crafting state with
    /// FUN_142f37fe0) [P]. Layout: <c>{bool success, str message}</c>. Sent for every start request, a crafting or a
    /// salvage one (Game/Production/Crafting.HandleStart / SendStartResponse): success with an empty message, or the
    /// reason it was refused (the server's own English texts, or a client text for a Lumen Station unlock).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.StartResponse, Direction.ToClient)]
    public sealed class RecipeStartResponse : ZoneMessage
    {
        /// <summary>The craft started.</summary>
        public bool Success { get; set; }
        /// <summary>Why not (empty on success); the client prints it.</summary>
        public string Message { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Success = reader.ReadBool();
            Message = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Success);
            writer.WriteStr(Message);
        }
    }
}
