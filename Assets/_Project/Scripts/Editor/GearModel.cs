using ProjectZ.Core;

namespace ProjectZ.Editor
{
    /// <summary>What a player wears on top of the clothes. It uses the joints of <see cref="Human"/>.</summary>
    public sealed partial class BodyModel
    {
        /// <summary>In the order in which PlayerFigure shows them: the three bags, then the armour.</summary>
        public static readonly string[] GearNames = { "SmallBag", "Backpack", "HikingPack", "Vest", "Helmet" };

        /// <summary>In their palettes Shirt is the main colour, Trousers a second one, Detail metal, and Dark the straps.</summary>
        public static BodyModel Gear(string name)
        {
            BodyModel model = Skeleton(1f);
            switch (name)
            {
                case "SmallBag":
                    // At the left hip, with a strap over the right shoulder.
                    model.Box(Bone.Hips, Dye.Shirt, -0.215f, 0.76f, -0.02f, 0.1f, 0.21f, 0.26f, (0.01f, 0.02f));
                    model.Box(Bone.Hips, Dye.Trousers, -0.225f, 0.86f, -0.02f, 0.105f, 0.12f, 0.27f, (0.01f, 0f));
                    model.Box(Bone.Hips, Dye.Detail, -0.282f, 0.86f, -0.02f, 0.012f, 0.03f, 0.05f);
                    for (int i = 0; i < 6; i++)
                    {
                        // In steps, because a box cannot stand at an angle.
                        float x = -0.17f + i * 0.055f, y = 1f + i * 0.072f;
                        model.Box(Bone.Chest, Dye.Dark, x, y, 0.118f, 0.058f, 0.085f, 0.022f);
                        model.Box(Bone.Chest, Dye.Dark, x, y, -0.118f, 0.058f, 0.085f, 0.022f);
                    }

                    break;

                case "Backpack":
                    Straps(0.1f);
                    model.Box(Bone.Chest, Dye.Shirt, 0f, 1.02f, -0.225f, 0.31f, 0.4f, 0.18f, (0.02f, 0.03f));
                    model.Box(Bone.Chest, Dye.Trousers, 0f, 1.34f, -0.225f, 0.32f, 0.1f, 0.2f, (0.03f, 0.03f));
                    model.Box(Bone.Chest, Dye.Trousers, 0f, 1.05f, -0.335f, 0.23f, 0.18f, 0.06f, (0.01f, 0.01f));
                    model.Box(Bone.Chest, Dye.Detail, 0f, 1.21f, -0.35f, 0.05f, 0.03f, 0.05f);
                    break;

                case "HikingPack":
                    Straps(0.1f);
                    model.Box(Bone.Chest, Dye.Shirt, 0f, 0.94f, -0.245f, 0.34f, 0.56f, 0.22f, (0.015f, 0.03f));
                    model.Box(Bone.Chest, Dye.Trousers, 0f, 1.48f, -0.245f, 0.35f, 0.09f, 0.25f, (0.03f, 0.03f));
                    model.Box(Bone.Chest, Dye.Trousers, 0f, 0.98f, -0.375f, 0.25f, 0.24f, 0.07f, (0.01f, 0.01f));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        model.Box(Bone.Chest, Dye.Trousers, side * 0.2f, 0.97f, -0.245f, 0.07f, 0.26f, 0.15f, (0.01f, 0.01f));
                        model.Box(Bone.Chest, Dye.Dark, side * 0.1f, 1.02f, -0.36f, 0.03f, 0.5f, 0.02f);
                    }

                    // A mat below and a rolled blanket on top.
                    model.Box(Bone.Chest, Dye.Shoes, 0f, 0.83f, -0.255f, 0.46f, 0.12f, 0.13f);
                    model.Box(Bone.Chest, Dye.Hair, 0f, 1.57f, -0.245f, 0.42f, 0.11f, 0.12f, (0f, 0.02f));
                    break;

                case "Vest":
                    model.Box(Bone.Chest, Dye.Shirt, 0f, 1.03f, 0f, 0.37f, 0.27f, 0.27f, (-0.02f, 0f));
                    model.Box(Bone.Chest, Dye.Shirt, 0f, 1.3f, 0f, 0.41f, 0.09f, 0.275f, (0.05f, 0.01f));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        model.Box(Bone.Chest, Dye.Trousers, side * 0.12f, 1.37f, 0f, 0.075f, 0.1f, 0.25f, (0f, 0.05f));
                        model.Box(Bone.Chest, Dye.Dark, side * 0.185f, 1.08f, 0f, 0.025f, 0.12f, 0.285f);
                    }

                    // Plates and pouches.
                    model.Box(Bone.Chest, Dye.Trousers, 0f, 1.2f, 0.14f, 0.25f, 0.16f, 0.03f, (0.02f, 0.01f));
                    model.Box(Bone.Chest, Dye.Trousers, 0f, 1.12f, -0.14f, 0.27f, 0.24f, 0.03f, (0.02f, 0.01f));
                    for (int i = -1; i <= 1; i++) model.Box(Bone.Chest, Dye.Dark, i * 0.095f, 1.05f, 0.155f, 0.08f, 0.12f, 0.05f, (0.005f, 0.01f));
                    break;

                case "Helmet":
                    model.Box(Bone.Head, Dye.Shirt, 0f, 1.68f, -0.005f, 0.235f, 0.07f, 0.265f, (0.005f, 0.005f));
                    model.Box(Bone.Head, Dye.Shirt, 0f, 1.75f, -0.005f, 0.225f, 0.08f, 0.255f, (0.055f, 0.06f));
                    model.Box(Bone.Head, Dye.Trousers, 0f, 1.7f, 0.135f, 0.19f, 0.022f, 0.05f, (0.02f, 0f));
                    model.Box(Bone.Head, Dye.Trousers, 0f, 1.6f, -0.115f, 0.21f, 0.1f, 0.05f);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        model.Box(Bone.Head, Dye.Trousers, side * 0.108f, 1.58f, -0.02f, 0.03f, 0.11f, 0.11f);
                        model.Box(Bone.Head, Dye.Dark, side * 0.098f, 1.5f, 0.025f, 0.014f, 0.1f, 0.025f);
                    }

                    break;
            }

            return model;

            void Straps(float aside)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    model.Box(Bone.Chest, Dye.Dark, side * aside, 1.1f, 0.13f, 0.05f, 0.33f, 0.03f);
                    model.Box(Bone.Chest, Dye.Dark, side * aside, 1.42f, -0.02f, 0.05f, 0.045f, 0.3f);
                }
            }
        }
    }
}
