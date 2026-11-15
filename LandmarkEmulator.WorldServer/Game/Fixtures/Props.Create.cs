// Props.Create.cs: part of the partial class Props (main file: Props.cs).
//
// Making the prop entity itself (fresh guid and transient id, the PropData that opens the client's placement gizmo),
// Duplicate, and server-side moves and undo / redo of a move.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>A placed prop's position, rotation and scale (PropBase Save vectors 0-2).</summary>
        public readonly record struct Transform(Vector4 Position, Vector4 Rotation, Vector4 Scale);

        /// <summary>
        /// Undo / redo of a prop move: back to <paramref name="to"/> when the player may still rearrange it there.
        /// The player's client is told with PropBase 0x10 <see cref="PropUndoRedoNotification"/>; it moves its copy and
        /// any open gizmo. Others get the move like any other once it settles (Update).
        /// </summary>
        public static bool UndoMove(Player player, ulong guid, Transform to)
        {
            PlacedProp prop = Find(guid);
            var target = new Vector3(to.Position.X, to.Position.Y, to.Position.Z);
            if (prop == null || !prop.Placed || prop.Zone != player.ZoneId || !MayRearrange(player, prop)
                || (prop.OwnerGuid == player.PlayerGuid ? !MayPlaceAt(player, target, prop.Zone) : !MayDecorateAt(player, target, prop.Zone)))
                return false;
            prop.Spawn.Position = to.Position;
            prop.Spawn.Rotation = to.Rotation;
            prop.Spawn.Scale = to.Scale;
            prop.MovedAt = GameClock.UtcNow;
            prop.MovedBy = player.PlayerGuid;
            Persist(prop);
            player.Send(new PropUndoRedoNotification
            {
                Player = player.PlayerGuid,
                Prop = guid,
                Position = to.Position,
                Rotation = to.Rotation,
                Scale = to.Scale
            });
            return true;
        }

        /// <summary>
        /// The server moves a placed prop (Pioneer.Slab: a Starting Location left under a new slab goes onto its top). Saved
        /// at once and, once it settles, sent to everyone streaming it as a player's settled move is (<see cref="Update"/>;
        /// no mover's client is skipped: nobody moved it by hand).
        /// </summary>
        public static void MoveTo(PlacedProp prop, Vector3 position)
        {
            if (prop == null || !prop.Placed)
                return;
            prop.Spawn.Position = new Vector4(position, 1f);
            prop.MovedAt = GameClock.UtcNow;
            prop.MovedBy = 0;
            Persist(prop);
        }

        /// <summary>
        /// A new prop owned by a player: its prop definition, a fresh guid and transient id, and the spawn packet at the
        /// given position.
        /// </summary>
        private static PlacedProp Create(Player owner, uint propId, uint modelId, uint nameId, Vector3 position)
        {
            var prop = new PlacedProp
            {
                PropId = propId,
                OwnerGuid = owner.PlayerGuid,
                Zone = owner.ZoneId,
                Spawn = new PlayerUpdateAddLightweightProp
                {
                    Guid = (ulong)Interlocked.Increment(ref nextGuid),
                    TransientId = TransientIds.Next(),
                    NameId = nameId,
                    ModelId = modelId,
                    Position = new Vector4(position, 1f),
                    OwnerGuid = owner.PlayerGuid
                }
            };
            lock (sync)
            {
                props.Add(prop);
                byGuid[prop.Spawn.Guid] = prop;
            }
            return prop;
        }

        /// <summary>
        /// Bits of the PropData u8 after the name id (0.695 reader FUN_142fa7b40 +0x88, copied by the session start
        /// FUN_142fb9ba0 to the prop tool's +0x178; 0.589 the same): only the placement cancel reads them (Lua
        /// Prop.CancelObjectPlacement → 0.695 FUN_142fb3b80, 0.589 FUN_1435488d0 → FUN_142f14cb0, identical tests), for a
        /// new placement (tool mode 5):
        /// <list type="bullet">
        /// <item>0x20 set: Escape restores the prop to where the session started (FUN_142ec4e60 on the start transform +
        /// FUN_142fbf3e0, which sends a Save of it) — used for a placed prop put back on the cursor
        /// (<see cref="BeginReplacement"/>);</item>
        /// <item>else 0x40 set: Escape sends PropPickUp with u8 1 (the radial menu's Recycle, FUN_142fb63e0);</item>
        /// <item>else Escape sends PropPickUp with u8 0 (Send to Inventory, FUN_142fb66a0).</item>
        /// </list>
        /// <b>Inferred</b> (no capture of a live server's PropData): live set 0x40 for placements paid with recipe
        /// materials, so a cancelled one gives the materials back, and neither for one placed from a bag item. The server
        /// answers both pick-ups by what was paid anyway (<see cref="PickUp"/>).
        /// </summary>
        private const byte PlacementFlagRestoreOnCancel = 0x20, PlacementFlagRecycleOnCancel = 0x40;

        /// <summary>
        /// PropBase sub 2 <see cref="PropAccessReply"/> (PropData; placement session FUN_142f1ab30) of a prop: its guid, prop
        /// id, name, the new-placement flag (set for a palette placement, clear for a placed prop the player moves or
        /// fine-tunes: see <see cref="PropAccessReply.NewPlacement"/>), its rotation, name id and placement flags
        /// (<see cref="PlacementFlagRecycleOnCancel"/>).
        /// </summary>
        private static PropAccessReply BuildPropData(ulong playerGuid, PlacedProp prop, bool newPlacement = true, byte flags = 0)
            => new()
            {
                Player = playerGuid,
                Success = true,
                Prop = prop.Spawn.Guid,
                PropId = prop.PropId,
                Name = prop.CustomName,
                NewPlacement = newPlacement,
                Rotation = prop.Spawn.Rotation,
                NameId = prop.Spawn.NameId,
                PlacementFlags = flags
            };

        /// <summary>
        /// PropBase 0x0F Duplicate {u64 prop guid, u64 player, u8, u8}: places another of the same prop (paid like a
        /// palette placement) with the original's tint and name. Its settings (a creature's Reaction / faction and
        /// respawn, a timer's duration...) follow when the copy is placed: P4352 (1 Apr 2016) a duplicated creature
        /// keeps its name, faction and respawn settings (TASKS 6.30). Settings are copied at placement, not
        /// here, so a cancelled copy leaves nothing behind.
        /// </summary>
        public static void Duplicate(Player session, ulong guid)
        {
            PlacedProp original = Editable(session, guid);
            if (original == null)
                return;
            var owned = Inventory.ItemDefinitionManager.ItemsForProp(original.PropId)
                .SelectMany(d => session.Inventory.Items.Where(i => i.ItemDefinitionId == d.Id && i.Count > 0))
                .FirstOrDefault();
            PlacedProp copy = owned != null
                ? BeginPlacement(session, original.PropId, owned.ItemDefinitionId, owned.Id)
                : BeginPlacement(session, original.PropId);
            if (copy == null)
                return;
            copy.Spawn.TintAlias = original.Spawn.TintAlias;
            copy.DuplicateOf = original.Spawn.Guid;
            if (!string.IsNullOrEmpty(original.CustomName))
            {
                // The name shows on the copy at once (the owner already has it spawned for placement; others get it with
                // the copy's spawn once it is placed, SendSpawns).
                copy.CustomName = original.CustomName;
                session.Send(PropNameUpdate(copy));
            }
        }
    }
}
