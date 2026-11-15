// Player.Persistence.cs: part of the partial class Player (main file: Player.cs).
//
// The Player's writes to the character database, all on Db.Characters (rewrite steps P3c-P3f, docs/refactor-plan.md "The
// Player entity"): the save for a world move (moved from WorldSession.Character.cs in step P3c), the online marking, the
// played time and the periodic position save (moved from there in step P3f). The other writes of the character's state
// stay with it: the appearance and profile saves (Player.Appearance.cs, Player.Profile.cs), the action slots
// (Player.ActionBar.cs) and the inventory's own.

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>
        /// Leaving for another world (cross-world travel, B.10): the target landscape and world (LastServerId, so the next
        /// login goes there too) are saved; the returned task finishes when they are written, before the hand-over.
        /// </summary>
        public System.Threading.Tasks.Task SaveForWorldMove(uint zoneId, ulong serverWorld)
        {
            if (currentCharacter == null)
                return System.Threading.Tasks.Task.CompletedTask;
            currentCharacter.ZoneId = zoneId;
            currentCharacter.LastServerId = serverWorld;
            ulong characterId = currentCharacter.Id;
            return Db.Characters.Save(c =>
            {
                var model = new CharacterModel { Id = characterId };
                c.Character.Attach(model);
                model.ZoneId = zoneId;
                model.LastServerId = serverWorld;
                c.MarkModified(model, nameof(model.ZoneId));
                c.MarkModified(model, nameof(model.LastServerId));
            });
        }

        /// <summary>Records that the character is (or just was) in the world: build site upkeep counts from this.</summary>
        public void MarkOnline()
        {
            if (Character == null)
                return;
            ulong characterId = Character.Id;
            DateTime now = GameClock.UtcNow;
            Character.LastOnline = now;
            uint logins = ++Character.LoginCount;
            enteredWorld = now;
            Db.Characters.Save(c =>
            {
                var model = new CharacterModel { Id = characterId };
                c.Character.Attach(model);
                model.LastOnline = now;
                model.LoginCount = logins;
            });
        }

        /// <summary>When the player entered the world this session (for played time).</summary>
        private DateTime? enteredWorld;

        /// <summary>
        /// Adds the whole minutes spent in the world since the last call to the character's played minutes (on logout
        /// and with each periodic position save, so a server stop loses less than one save interval).
        /// </summary>
        private void SavePlayedTime(bool leaving = false)
        {
            if (Character == null || enteredWorld is not DateTime start)
                return;
            uint minutes = (uint)Math.Max(0, (GameClock.UtcNow - start).TotalMinutes);
            enteredWorld = leaving ? null : start.AddMinutes(minutes);   // keep the part-minute for next time
            if (minutes == 0)
                return;
            uint played = Character.PlayedMinutes += minutes;
            ulong characterId = Character.Id;
            Db.Characters.SaveFields(new CharacterModel { Id = characterId },
                model => model.PlayedMinutes = played, nameof(CharacterModel.PlayedMinutes));
        }

        private void SavePosition()
        {
            if (!positionDirty || Character == null || lastPosition is not Vector3 position)
                return;
            Quaternion rotation = lastRotation ?? new Quaternion(Character.RotationX, Character.RotationY,
                Character.RotationZ, Character.RotationW);

            positionDirty = false;
            sinceLastPositionSave.Restart();

            Character.PositionX = position.X;
            Character.PositionY = position.Y;
            Character.PositionZ = position.Z;
            Character.RotationX = rotation.X;
            Character.RotationY = rotation.Y;
            Character.RotationZ = rotation.Z;
            Character.RotationW = rotation.W;

            ulong characterId = Character.Id;
            Db.Characters.Save(c =>
            {
                var model = new CharacterModel { Id = characterId };
                c.Character.Attach(model);
                model.PositionX = position.X;
                model.PositionY = position.Y;
                model.PositionZ = position.Z;
                model.RotationX = rotation.X;
                model.RotationY = rotation.Y;
                model.RotationZ = rotation.Z;
                model.RotationW = rotation.W;
                c.MarkModified(model, nameof(model.PositionX), nameof(model.PositionY), nameof(model.PositionZ),
                    nameof(model.RotationX), nameof(model.RotationY), nameof(model.RotationZ), nameof(model.RotationW));
            }).ContinueWith(t => log.Error(t.Exception, $"Failed to save position for character {characterId}."),
                System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
        }
    }
}
