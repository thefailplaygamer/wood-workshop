using System.Collections.Generic;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Core.Simulation
{
    /// <summary>
    /// A way across the floor that goes around the machines. A grid of half metre cells over
    /// the hall and the yard, machines punched out of it, and the shortest way through what is
    /// left.
    ///
    /// Half a metre because that is about a person's shoulders, and because a hall of sixteen
    /// by sixteen metres is then a grid of a thousand cells, which is nothing to search.
    ///
    /// There are two of these grids on top of each other: the ground, where everything happens,
    /// and the mezzanine, which is nothing but air until somebody builds a deck into it. A
    /// stair cell is where the two meet, and it is the only way from one to the other.
    /// </summary>
    public sealed class Walk
    {
        public const float Cell = 0.5f;

        /// <summary>The ground and the deck above it.</summary>
        public const int Levels = 2;
        public const int Ground = 0;
        public const int Deck = 1;

        /// <summary>
        /// The corners the grid spans. Every room and every piece of ground the firm can ever
        /// buy has to lie inside it, or the people walk to the edge and stand there. A play
        /// test compares these four numbers against the world, so a new room cannot forget it.
        ///
        /// Half a metre a cell, so the whole thing is about seven thousand cells a level, which
        /// is still nothing to search.
        /// </summary>
        public const float WorksMinX = -28f;
        public const float WorksMinZ = -10f;
        public const float WorksMaxX = 20f;
        public const float WorksMaxZ = 24f;

        /// <summary>The corner the grid starts at, and how many cells it has.</summary>
        public readonly float MinX;
        public readonly float MinZ;
        public readonly int Columns;
        public readonly int Rows;

        readonly bool[] _open;
        readonly bool[] _stairs;

        /// <summary>Which turn of the machines this grid was built from.</summary>
        public int Built;

        public Walk(float minX, float minZ, float maxX, float maxZ)
        {
            MinX = minX;
            MinZ = minZ;
            Columns = (int)((maxX - minX) / Cell) + 1;
            Rows = (int)((maxZ - minZ) / Cell) + 1;

            if (Columns < 1) Columns = 1;
            if (Rows < 1) Rows = 1;

            _open = new bool[Columns * Rows * Levels];
            _stairs = new bool[Columns * Rows];

            Clear();
        }

        /// <summary>
        /// Bare floor downstairs and nothing but air upstairs. A deck has to be built into the
        /// grid every time, because a hall that was sold again leaves no deck behind.
        /// </summary>
        void Clear()
        {
            int flat = Columns * Rows;

            for (int i = 0; i < flat; i++)
            {
                _open[i] = true;
                _open[flat + i] = false;
                _stairs[i] = false;
            }
        }

        public bool Open(int column, int row, int level)
        {
            if (column < 0 || row < 0 || column >= Columns || row >= Rows) return false;
            if (level < 0 || level >= Levels) return false;

            return _open[(level * Rows + row) * Columns + column];
        }

        /// <summary>The ground, which is where almost everything happens.</summary>
        public bool Open(int column, int row) => Open(column, row, Ground);

        /// <summary>Whether somebody standing on this cell can change level here.</summary>
        public bool Stair(int column, int row)
        {
            if (column < 0 || row < 0 || column >= Columns || row >= Rows) return false;

            return _stairs[row * Columns + column];
        }

        public int ColumnOf(float x)
        {
            int column = (int)System.Math.Round((x - MinX) / Cell);
            return column < 0 ? 0 : column >= Columns ? Columns - 1 : column;
        }

        public int RowOf(float z)
        {
            int row = (int)System.Math.Round((z - MinZ) / Cell);
            return row < 0 ? 0 : row >= Rows ? Rows - 1 : row;
        }

        public float XOf(int column) => MinX + column * Cell;
        public float ZOf(int row) => MinZ + row * Cell;

        /// <summary>
        /// What the world has standing in it that nobody walks through, and what it has built
        /// to walk on: walls, the deck and the stairs. The core has no walls, the world has
        /// them, so whoever builds the world leaves the answer here. Nothing set means bare
        /// floor, which is what a test without a world should see.
        /// </summary>
        public static System.Action<Walk> Solid;

        /// <summary>
        /// Punches out of the grid what nobody can walk through: the machines, the furniture
        /// the world has put down, and the walls. Called again whenever a machine is put down
        /// or taken away or the building itself changes, and that is counted, so nobody
        /// rebuilds it every tick.
        /// </summary>
        public void Build(ContentDatabase content, Factory factory)
        {
            Clear();

            var world = Solid;
            if (world != null) world(this);

            if (content == null || factory == null) return;

            foreach (var machine in factory.All)
            {
                var def = content.Machine(machine.KindId);
                if (def == null) continue;

                float width, depth;
                Factory.Footprint(def, machine.Yaw, out width, out depth);

                Block(machine.X, machine.Z, width, depth, machine.Level);
            }

            factory.BlockFurniture(this);
        }

        /// <summary>
        /// Shuts every cell a rectangle touches. Half a cell of slack on each side, so nobody
        /// walks along a machine with their shoulder inside it.
        /// </summary>
        public void Block(float x, float z, float width, float depth, int level)
        {
            Fill(x, z, width, depth, level, false);
        }

        /// <summary>The same on the ground, which is where the walls and the furniture stand.</summary>
        public void Block(float x, float z, float width, float depth)
        {
            Block(x, z, width, depth, Ground);
        }

        /// <summary>
        /// Lays a piece of deck into the grid: upstairs is air everywhere else, so this is what
        /// makes the mezzanine walkable at all. Half a cell of slack is taken off each side
        /// instead of added, because the edge of a deck is a drop and not a wall.
        /// </summary>
        public void Lay(float x, float z, float width, float depth)
        {
            float slack = Cell;

            float wide = width - slack;
            float deep = depth - slack;

            if (wide <= 0f || deep <= 0f) return;

            Fill(x, z, wide, deep, Deck, true);
        }

        /// <summary>
        /// Marks where a stair stands. Both levels are open there and the way up is allowed,
        /// which is the one place a hand can change floors.
        /// </summary>
        public void Flight(float x, float z, float width, float depth)
        {
            Fill(x, z, width, depth, Ground, true);
            Fill(x, z, width, depth, Deck, true);

            int fromColumn = ColumnOf(x - width / 2f);
            int toColumn = ColumnOf(x + width / 2f);
            int fromRow = RowOf(z - depth / 2f);
            int toRow = RowOf(z + depth / 2f);

            for (int row = fromRow; row <= toRow; row++)
                for (int column = fromColumn; column <= toColumn; column++)
                    _stairs[row * Columns + column] = true;
        }

        void Fill(float x, float z, float width, float depth, int level, bool open)
        {
            if (level < 0 || level >= Levels) return;

            float slack = open ? 0f : Cell * 0.5f;

            int fromColumn = ColumnOf(x - width / 2f - slack);
            int toColumn = ColumnOf(x + width / 2f + slack);
            int fromRow = RowOf(z - depth / 2f - slack);
            int toRow = RowOf(z + depth / 2f + slack);

            for (int row = fromRow; row <= toRow; row++)
                for (int column = fromColumn; column <= toColumn; column++)
                    _open[(level * Rows + row) * Columns + column] = open;
        }

        /// <summary>
        /// The way from one spot to another, as a list of points, the target last. Null when
        /// there is no way at all, which is a thing the caller has to handle: a machine walled
        /// in by other machines is a mistake the player made and should see.
        ///
        /// A blocked start or target is allowed: the search begins and ends at the nearest open
        /// cell, because a hand standing in a doorway should not be stuck for good.
        /// </summary>
        public List<Step> Find(int fromLevel, float fromX, float fromZ,
                               int toLevel, float toX, float toZ)
        {
            int start = Nearest(ColumnOf(fromX), RowOf(fromZ), fromLevel);
            int goal = Nearest(ColumnOf(toX), RowOf(toZ), toLevel);

            if (start < 0 || goal < 0) return null;
            if (start == goal) return new List<Step> { new Step(toX, toZ, toLevel) };

            int count = Columns * Rows * Levels;

            var came = new int[count];
            var cost = new int[count];
            var done = new bool[count];

            for (int i = 0; i < count; i++)
            {
                came[i] = -1;
                cost[i] = int.MaxValue;
            }

            cost[start] = 0;

            // A small open list, scanned instead of sorted. At a thousand cells that is faster
            // than a heap and it cannot sort two equal cells differently on two machines.
            var open = new List<int> { start };

            while (open.Count > 0)
            {
                int best = 0;
                int bestScore = int.MaxValue;

                for (int i = 0; i < open.Count; i++)
                {
                    int at = open[i];
                    int score = cost[at] + Guess(at, goal);

                    if (score >= bestScore) continue;

                    bestScore = score;
                    best = i;
                }

                int here = open[best];
                open.RemoveAt(best);

                if (here == goal) break;
                if (done[here]) continue;

                done[here] = true;

                int flat = here % (Columns * Rows);
                int level = here / (Columns * Rows);
                int column = flat % Columns;
                int row = flat / Columns;

                for (int dir = 0; dir < 8; dir++)
                {
                    int dc = _around[dir * 2];
                    int dr = _around[dir * 2 + 1];

                    int nextColumn = column + dc;
                    int nextRow = row + dr;

                    if (!Open(nextColumn, nextRow, level)) continue;

                    // No cutting a corner diagonally past two machines that touch.
                    if (dc != 0 && dr != 0 &&
                        (!Open(column + dc, row, level) || !Open(column, row + dr, level)))
                        continue;

                    int next = (level * Rows + nextRow) * Columns + nextColumn;
                    if (done[next]) continue;

                    int step = dc != 0 && dr != 0 ? 14 : 10;
                    Reach(open, came, cost, here, next, step);
                }

                // Up or down, where a stair stands. It costs what two steps cost, because
                // stairs are slower than floor and a hand should not take them for a shortcut.
                if (!Stair(column, row)) continue;

                for (int other = 0; other < Levels; other++)
                {
                    if (other == level) continue;
                    if (!Open(column, row, other)) continue;

                    int next = (other * Rows + row) * Columns + column;
                    if (done[next]) continue;

                    Reach(open, came, cost, here, next, 20);
                }
            }

            if (came[goal] < 0 && goal != start) return null;

            var way = new List<Step>();

            for (int at = goal; at >= 0; at = came[at])
            {
                int flat = at % (Columns * Rows);
                way.Add(new Step(XOf(flat % Columns), ZOf(flat / Columns), at / (Columns * Rows)));
                if (at == start) break;
            }

            way.Reverse();

            // The last step is the spot that was asked for, as long as that spot can be stood
            // on. Inside a machine it stays the open cell beside it.
            if (way.Count > 0 && Open(ColumnOf(toX), RowOf(toZ), toLevel))
                way[way.Count - 1] = new Step(toX, toZ, toLevel);

            return way;
        }

        /// <summary>The way across the ground, which is what almost everybody is asking for.</summary>
        public List<Step> Find(float fromX, float fromZ, float toX, float toZ) =>
            Find(Ground, fromX, fromZ, Ground, toX, toZ);

        static void Reach(List<int> open, int[] came, int[] cost, int here, int next, int step)
        {
            int now = cost[here] + step;
            if (now >= cost[next]) return;

            cost[next] = now;
            came[next] = here;

            if (!open.Contains(next)) open.Add(next);
        }

        /// <summary>
        /// The open cell closest to this one. By real distance and not by the order of the
        /// search, so a machine always has the same side to stand on. A spot inside a machine
        /// still gets a way, it just starts beside it.
        /// </summary>
        int Nearest(int column, int row, int level)
        {
            if (level < 0 || level >= Levels) return -1;
            if (Open(column, row, level)) return (level * Rows + row) * Columns + column;

            int best = -1;
            int bestFar = int.MaxValue;

            for (int ring = 1; ring < 12; ring++)
            {
                for (int dr = -ring; dr <= ring; dr++)
                    for (int dc = -ring; dc <= ring; dc++)
                    {
                        if (System.Math.Abs(dc) != ring && System.Math.Abs(dr) != ring) continue;
                        if (!Open(column + dc, row + dr, level)) continue;

                        int far = dc * dc + dr * dr;
                        if (far >= bestFar) continue;

                        bestFar = far;
                        best = (level * Rows + row + dr) * Columns + column + dc;
                    }

                // One ring further can still be closer across a corner, so the ring after the
                // first hit is searched as well and then it stops.
                if (best >= 0) break;
            }

            return best;
        }

        /// <summary>
        /// Where somebody can stand to reach this spot: the spot itself when it is open, and
        /// otherwise the open cell beside it. This is how a machine gets a place to stand.
        /// </summary>
        public bool Spot(int level, float x, float z, out float spotX, out float spotZ)
        {
            int at = Nearest(ColumnOf(x), RowOf(z), level);

            if (at < 0)
            {
                spotX = x;
                spotZ = z;
                return false;
            }

            int flat = at % (Columns * Rows);

            spotX = XOf(flat % Columns);
            spotZ = ZOf(flat / Columns);
            return true;
        }

        /// <summary>The same on the ground.</summary>
        public bool Spot(float x, float z, out float spotX, out float spotZ) =>
            Spot(Ground, x, z, out spotX, out spotZ);

        /// <summary>
        /// What is left to walk at best, in the same tenths the steps are counted in. Diagonal
        /// steps cost fourteen, so the guess has to allow for them or it would overshoot. A
        /// level between here and there costs at least one flight, which is twenty.
        /// </summary>
        int Guess(int from, int to)
        {
            int flat = Columns * Rows;

            int dc = System.Math.Abs(from % flat % Columns - to % flat % Columns);
            int dr = System.Math.Abs(from % flat / Columns - to % flat / Columns);

            int straight = dc > dr ? dc - dr : dr - dc;
            int diagonal = dc < dr ? dc : dr;

            int climb = from / flat != to / flat ? 20 : 0;

            return straight * 10 + diagonal * 14 + climb;
        }

        static readonly int[] _around =
        {
            1, 0, -1, 0, 0, 1, 0, -1,
            1, 1, 1, -1, -1, 1, -1, -1
        };

        /// <summary>One point of a way, and which floor it is on.</summary>
        public struct Step
        {
            public readonly float X;
            public readonly float Z;
            public readonly int Level;

            public Step(float x, float z, int level = Ground)
            {
                X = x;
                Z = z;
                Level = level;
            }
        }
    }
}
