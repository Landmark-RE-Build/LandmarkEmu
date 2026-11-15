// InstancedGame 0x10D: the shape of the four editor and settings requests that carry only the game (rewrite Phase 4
// lane L6; read by hand in Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A request of the game table's editor that names only the game: <c>{u64 game}</c>. Lenient, as the old reader was
    /// (<c>body.Length &gt;= 8 ? u64 : 0</c>): a shorter body reads as game 0 (= the game of the site the player stands on)
    /// with <see cref="ZoneMessage.Truncated"/> set; whatever is left is <see cref="Tail"/>.
    /// </summary>
    public abstract class InstancedGameGameRequest : ZoneMessage
    {
        /// <summary>The game's guid; 0 = the game of the site the player stands on.</summary>
        public ulong Game { get; set; }
        /// <summary>Bytes after the game, or the whole body when it is shorter than 8 (kept, not used).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU64(out ulong game))
                Truncated = true;
            Game = game;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteU64(Game);
            writer.WriteBytes(Tail);
        }
    }

    /// <summary>
    /// InstancedGamePropRecipeRequest, 0x10D sub 5, C→S [P] (the 0.589 and 0.695 clients' functions): the game
    /// editor opens; answered with <see cref="InstancedGamePropRecipe"/> to a player who may edit the site.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.PropRecipeRequest, Direction.ToServer)]
    public sealed class InstancedGamePropRecipeRequest : InstancedGameGameRequest { }

    /// <summary>
    /// InstancedGameGetConfigurationRequestPacket, 0x10D sub 0xD (0.695 only), C→S [P]: the client asks for the game's
    /// settings on entering the site and when the editor's settings open; answered with
    /// <see cref="InstancedGameGetConfigurationResponse"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.GetConfigurationRequest, Direction.ToServer)]
    public sealed class InstancedGameGetConfigurationRequest : InstancedGameGameRequest { }

    /// <summary>
    /// InstancedGameStartRequest, 0x10D sub 0x10 (0.589 0xF), C→S [P] (0.695 FUN_1434db7e0, and the 0.589 client's function): the
    /// editor's Enable.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.StartRequest, Direction.ToServer)]
    public sealed class InstancedGameStartRequest : InstancedGameGameRequest { }

    /// <summary>
    /// InstancedGameEndRequest, 0x10D sub 0x11 (0.589 0x10), C→S [P] (0.695 FUN_1434da430, and the 0.589 client's function): the
    /// editor's Disable.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.EndRequest, Direction.ToServer)]
    public sealed class InstancedGameEndRequest : InstancedGameGameRequest { }
}
