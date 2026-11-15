// Player.Profile.cs: part of the partial class Player (main file: Player.cs).
//
// The character's profile and preferences: chat languages, bio, the client preference document, inventory filters and
// the chat bubble. Moved whole from WorldSession.Profile.cs in rewrite step P3a (docs/refactor-plan.md "The Player
// entity").

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>The client's preferred chat languages (PlayerUpdate 0x1A PreferredLanguages flags).</summary>
        public uint PreferredLanguages { get; set; }

        /// <summary>The character's profile text (0.695 Bio; "" for none).</summary>
        public string Bio => currentCharacter?.Bio ?? "";

        /// <summary>
        /// The character's client preference document (Game.Characters.Preferences, zone opcode 0x03): as stored at login or as the
        /// client last sent it; null when none is stored (the live default is sent then).
        /// </summary>
        public byte[] PreferenceXml { get; set; }

        /// <summary>
        /// The character's saved bag filters (Game.Items.InventoryFilters, PlayerFilterUpdatePacket 0xDD sub 4): loaded at login,
        /// changed as the client reports, sent in SendSelfToClient's InventoryFilterManager. Lock the list to use it.
        /// </summary>
        public List<CharacterInventoryFilterModel> InventoryFilters { get; set; }

        /// <summary>The client's Bio limit (BioLengthMax); its own bad-word filter runs before it sends.</summary>
        public const int BioLengthMax = 512;

        /// <summary>The player changed their bio (PlayerUpdate SetPlayerBio): saved on the character.</summary>
        public void SetBio(string bio)
        {
            if (currentCharacter == null)
                return;
            bio ??= "";
            if (bio.Length > BioLengthMax)
                bio = bio[..BioLengthMax];
            currentCharacter.Bio = bio;
            ulong characterId = currentCharacter.Id;
            Db.Characters.SaveFields(new CharacterModel { Id = characterId },
                model => model.Bio = bio, nameof(CharacterModel.Bio));
        }

        /// <summary>The character's chat bubble colours and size (fg, bg, size; <see cref="Game.Social.ChatBubbleColor"/>).</summary>
        public (uint Foreground, uint Background, uint Size) ChatBubble => currentCharacter == null
            ? (Game.Social.ChatBubbleColor.DefaultForeground, Game.Social.ChatBubbleColor.DefaultBackground, Game.Social.ChatBubbleColor.DefaultSize)
            : (currentCharacter.ChatBubbleForeground, currentCharacter.ChatBubbleBackground, currentCharacter.ChatBubbleSize);

        /// <summary>The player chose new chat bubble colours (Command 0x15): kept on the character and saved.</summary>
        public void SetChatBubble(uint foreground, uint background, uint size)
        {
            if (currentCharacter == null)
                return;
            currentCharacter.ChatBubbleForeground = foreground;
            currentCharacter.ChatBubbleBackground = background;
            currentCharacter.ChatBubbleSize = size;
            ulong characterId = currentCharacter.Id;
            Db.Characters.SaveFields(new CharacterModel { Id = characterId }, model =>
            {
                model.ChatBubbleForeground = foreground;
                model.ChatBubbleBackground = background;
                model.ChatBubbleSize = size;
            }, nameof(CharacterModel.ChatBubbleForeground), nameof(CharacterModel.ChatBubbleBackground), nameof(CharacterModel.ChatBubbleSize));
        }
    }
}
