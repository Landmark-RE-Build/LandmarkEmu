// Pathing.Lines.cs: part of the partial class Pathing (main file: Pathing.cs).
//
// Straight lines and single steps on built tiles (world thread): the cheap walk along the floor that is tried before
// any path.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Pathing
    {
        // ---- straight lines and steps (world thread) ------------------------------------------------------------------

        /// <summary>
        /// World thread: can a creature walk the straight line from <paramref name="from"/> (where it stands) to
        /// <paramref name="to"/> on the floors of built tiles? Missing tiles are requested (<see cref="LineResult.Unknown"/>).
        /// </summary>
        public static LineResult Line(uint zone, Mode mode, Vector3 from, Vector3 to)
            => LineCore(Norm(zone), mode, from, to, build: false);

        private static LineResult LineCore(uint zone, Mode mode, Vector3 from, Vector3 to, bool build)
        {
            int cx = ColumnOf(from.X), cz = ColumnOf(from.Z);
            if (!Get(zone, mode, cx, cz, build, out Tile t, out int column))
                return LineResult.Unknown;
            int k = NearestFloor(t, column, from.Y, StartReach);
            if (k < 0)
                return LineResult.Mismatch;
            float y = FloorOf(t, column, k), ceiling = CeilingOf(t, column, k);
            if (!Get(zone, mode, ColumnOf(to.X), ColumnOf(to.Z), build, out Tile gt, out int gcolumn))
                return LineResult.Unknown;
            int gk = GoalFloor(gt, gcolumn, to.Y);
            if (gk < 0)
                return LineResult.Mismatch;
            float goalY = FloorOf(gt, gcolumn, gk);
            float dx = to.X - from.X, dz = to.Z - from.Z;
            int steps = (int)MathF.Ceiling(MathF.Sqrt(dx * dx + dz * dz) / (Cell * 0.5f));
            for (int s = 1; s <= steps; s++)
            {
                float f = (float)s / steps;
                int nx = ColumnOf(from.X + dx * f), nz = ColumnOf(from.Z + dz * f);
                if (nx == cx && nz == cz)
                    continue;
                if (nx != cx && nz != cz)
                {
                    // Through a corner: both side columns must pass as well.
                    foreach ((int sx, int sz) in new[] { (nx, cz), (cx, nz) })
                    {
                        if (!Get(zone, mode, sx, sz, build, out Tile st, out int scolumn))
                            return LineResult.Unknown;
                        if (PassableFloor(st, scolumn, y, ceiling) < 0)
                            return LineResult.Blocked;
                    }
                }
                if (!Get(zone, mode, nx, nz, build, out t, out column))
                    return LineResult.Unknown;
                k = PassableFloor(t, column, y, ceiling);
                if (k < 0)
                    return LineResult.Blocked;
                y = FloorOf(t, column, k);
                ceiling = CeilingOf(t, column, k);
                cx = nx;
                cz = nz;
            }
            return MathF.Abs(y - goalY) <= MaxClimb ? LineResult.Clear : LineResult.Blocked;
        }

        /// <summary>
        /// World thread: the floor a step from <paramref name="from"/> to <paramref name="next"/> lands on. <paramref name="here"/>
        /// is the floor under <paramref name="from"/> (to keep a client's height correction as an offset), <paramref name="there"/>
        /// the one under <paramref name="next"/>. <see cref="Probe.Unknown"/> when a tile isn't built or the creature isn't
        /// near a floor of the data (the caller falls back to its old floor search).
        /// </summary>
        public static Probe Step(uint zone, Mode mode, Vector3 from, Vector3 next, out float here, out float there)
        {
            zone = Norm(zone);
            here = there = from.Y;
            int cx = ColumnOf(from.X), cz = ColumnOf(from.Z), nx = ColumnOf(next.X), nz = ColumnOf(next.Z);
            if (!Get(zone, mode, cx, cz, false, out Tile t, out int column))
                return Probe.Unknown;
            int k = NearestFloor(t, column, from.Y, StartReach);
            if (k < 0)
                return Probe.Unknown;
            here = there = FloorOf(t, column, k);
            float ceiling = CeilingOf(t, column, k);
            if (nx == cx && nz == cz)
                return Probe.Found;
            if (nx != cx && nz != cz)
                foreach ((int sx, int sz) in new[] { (nx, cz), (cx, nz) })
                {
                    if (!Get(zone, mode, sx, sz, false, out Tile st, out int scolumn))
                        return Probe.Unknown;
                    if (PassableFloor(st, scolumn, here, ceiling) < 0)
                        return Probe.None;
                }
            if (!Get(zone, mode, nx, nz, false, out Tile nt, out int ncolumn))
                return Probe.Unknown;
            int nk = PassableFloor(nt, ncolumn, here, ceiling);
            if (nk < 0)
                return Probe.None;
            there = FloorOf(nt, ncolumn, nk);
            return Probe.Found;
        }
    }
}
