// Props.Persistence.cs: part of the partial class Props (main file: Props.cs).
//
// The world database: saving a placed prop's state and loading the props placed in earlier runs.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>
        /// Writes a placed prop's current state to the database (insert or update, off the game thread).
        /// </summary>
        private static void Persist(PlacedProp prop)
        {
            PlayerUpdateAddLightweightProp spawn = prop.Spawn;
            var model = new WorldPropModel
            {
                Id = spawn.Guid,
                PropId = prop.PropId,
                ModelId = spawn.ModelId,
                NameId = spawn.NameId,
                OwnerGuid = prop.OwnerGuid,
                PositionX = spawn.Position.X,
                PositionY = spawn.Position.Y,
                PositionZ = spawn.Position.Z,
                RotationX = spawn.Rotation.X,
                RotationY = spawn.Rotation.Y,
                RotationZ = spawn.Rotation.Z,
                RotationW = spawn.Rotation.W,
                Scale = spawn.Scale.X,
                ZoneId = prop.Zone,
                TintAlias = spawn.TintAlias,
                CustomName = prop.CustomName,
                Text = prop.Text,
                Disabled = prop.Disabled,
                PackGroup = prop.PackGroup,
                PackSpawner = prop.PackSpawner,
                PaidByItem = prop.PaidByItem,
                PaidByItemGuid = prop.PaidByItemGuid
            };
            Db.World.Save(c =>
            {
                if (c.WorldProp.Any(p => p.Id == model.Id))
                    c.WorldProp.Update(model);
                else
                    c.WorldProp.Add(model);
            }).ContinueWith(t => log.Error(t.Exception, $"Failed to save prop 0x{model.Id:X}."),
                System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
        }

        /// <summary>
        /// Loads the props placed in earlier runs (after the prop definitions).
        /// </summary>
        public static void LoadWorld()
        {
            List<WorldPropModel> stored = Db.World.GetWorldProps();
            lock (sync)
            {
                foreach (WorldPropModel model in stored)
                {
                    props.Add(new PlacedProp
                    {
                        PropId = model.PropId,
                        OwnerGuid = model.OwnerGuid,
                        Zone = model.ZoneId,
                        Placed = true,
                        CustomName = model.CustomName ?? "",
                        Text = model.Text ?? "",
                        Disabled = model.Disabled,
                        PackGroup = model.PackGroup,
                        PackSpawner = model.PackSpawner,
                        PaidByItem = model.PaidByItem,
                        PaidByItemGuid = model.PaidByItemGuid,
                        Spawn = new PlayerUpdateAddLightweightProp
                        {
                            Guid = model.Id,
                            TransientId = TransientIds.Next(),
                            NameId = model.NameId,
                            // The prop's current model (models fixed for this client apply to props saved before).
                            ModelId = model.PropId != 0 && propModels.TryGetValue(model.PropId, out uint current) ? current : model.ModelId,
                            Position = new Vector4(model.PositionX, model.PositionY, model.PositionZ, 1f),
                            Rotation = new Vector4(model.RotationX, model.RotationY, model.RotationZ, model.RotationW),
                            Scale = new Vector4(model.Scale, model.Scale, model.Scale, 1f),
                            OwnerGuid = model.OwnerGuid,
                            TintAlias = model.TintAlias ?? ""
                        }
                    });
                    if ((long)model.Id > Interlocked.Read(ref nextGuid))
                        Interlocked.Exchange(ref nextGuid, (long)model.Id);
                }
            }
            lock (sync)
            {
                foreach (PlacedProp part in props.Where(p => p.PackGroup != 0))
                    BindMover(part);
                foreach (PlacedProp p in props)
                    byGuid[p.Spawn.Guid] = p;
                IndexAllLocked();
            }
            log.Info($"Loaded {stored.Count} placed props ({byRegion.Count} stream region(s)).");
            // Linking Area hook: the Area Tool's trigger volumes, which give their props back the box size (the prop table
            // keeps one scale) and the area guid in the spawn, before anyone is sent them (TASKS 2.33).
            AreaDefinitions.Load();
        }
    }
}
