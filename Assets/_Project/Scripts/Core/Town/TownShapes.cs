using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectZ.TownPlan
{
    /// <summary>
    /// The plan of the town and the shape of its land. Both take seconds, so they are made in the background while somebody
    /// is in the menu, and kept for the next game.
    /// </summary>
    public sealed class TownShapes
    {
        // Lazy and not a plain field, because the menu and the game can ask at the same time.
        private static readonly System.Lazy<Task<TownLayout>> Planning = new System.Lazy<Task<TownLayout>>(() => Task.Run(Plan));
        private static readonly System.Lazy<Task<TownShapes>> Shaping = new System.Lazy<Task<TownShapes>>(() => Task.Run(() => new TownShapes(Layout)));

        private TownShapes(TownLayout layout)
        {
            // Pieces that do not depend on each other. Each gets its own parts, which are put together in the same order every time.
            var flat = new List<System.Func<TownModel.Model>>();
            foreach (KeyValuePair<Look, MeshShape> look in TownModel.OfStreets(layout)) flat.Add(() => new TownModel.Model { { look.Key, look.Value } });
            for (int i = 0; i < Draping.Parts; i++)
            {
                int part = i;
                flat.Add(() => TownModel.OfNature(layout, part));
            }

            var laid = new TownModel.Model[flat.Count][];
            Parallel.For(0, flat.Count, i => Draping.Lay(flat[i](), layout, laid[i] = new TownModel.Model[Draping.Parts]));
            Land = Draping.OfGrass(layout);
            Snow = new MeshShape[Draping.Parts];
            Ground = new MeshShape[Draping.Parts];
            Parallel.For(0, Draping.Parts, part =>
            {
                foreach (TownModel.Model[] piece in laid)
                {
                    if (piece[part] == null) continue;
                    Land[part] ??= new TownModel.Model();
                    foreach (KeyValuePair<Look, MeshShape> shape in piece[part]) Land[part].Of(shape.Key).Append(shape.Value);
                }

                if (Land[part] != null) Snow[part] = TownModel.SnowOnGround(Land[part]);
                Ground[part] = Draping.Walkable(layout, part);
            });
            Grass = layout.FindGrass();
        }

        /// <summary>The plan, which is the same on every computer. Waits for it when it is not there yet.</summary>
        public static TownLayout Layout => Planning.Value.GetAwaiter().GetResult();

        /// <summary>Waits for it when it is not there yet.</summary>
        public static TownShapes Current => Shaping.Value.GetAwaiter().GetResult();

        /// <summary>Whether nobody has to wait any more.</summary>
        public static bool IsReady => Shaping.Value.IsCompleted;

        /// <summary>What the land looks like, by parts. Null where there is nothing.</summary>
        public TownModel.Model[] Land { get; }

        /// <summary>The snow on each part of the land.</summary>
        public MeshShape[] Snow { get; }

        /// <summary>What people stand on, by parts.</summary>
        public MeshShape[] Ground { get; }

        /// <summary>Where grass grows, see TownLayout.FindGrass.</summary>
        public byte[] Grass { get; }

        /// <summary>Starts to make everything in the background.</summary>
        public static void Prepare() => _ = Shaping.Value;

        private static TownLayout Plan()
        {
            var layout = new TownLayout();
            // Both are made when somebody asks, which must not happen twice at the same time.
            layout.GroundAt(0f, 0f);
            _ = layout.Fires.Count;
            return layout;
        }
    }
}
