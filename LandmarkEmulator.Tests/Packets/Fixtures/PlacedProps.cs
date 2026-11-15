// PlacedProps.cs: placed props with an owner for the Fixtures lane's goldens (Phase 4 lane L3).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Places props the way Props.LoadWorld lists the saved ones (TickScene.PlaceProp's way, with an owner, which the
    /// scene's placement cannot set: PlacedProp.OwnerGuid is init-only), and takes them out again.
    /// </summary>
    internal static class PlacedProps
    {
        public static Props.PlacedProp PlaceOwned(ulong guid, uint propId, ulong owner, Vector3 at, uint zone = TickScene.Zone)
        {
            var p = new Props.PlacedProp
            {
                PropId = propId,
                OwnerGuid = owner,
                Spawn = new PlayerUpdateAddLightweightProp { Guid = guid, TransientId = (uint)guid, Position = new Vector4(at, 1f) },
                Zone = zone,
                Placed = true
            };
            lock (Props.SyncForTests)
            {
                Props.PropsForTests.Add(p);
                Props.ByGuidForTests[guid] = p;
                Props.IndexLockedForTests(p);
            }
            return p;
        }

        public static void Remove(IEnumerable<Props.PlacedProp> placed)
        {
            lock (Props.SyncForTests)
                foreach (Props.PlacedProp p in placed)
                {
                    Props.UnindexLockedForTests(p);
                    Props.PropsForTests.Remove(p);
                    Props.ByGuidForTests.Remove(p.Spawn.Guid);
                }
        }
    }
}
