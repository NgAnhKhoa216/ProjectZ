using ProjectZ.TownPlan;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEditor;
using UnityEngine;
using static ProjectZ.Editor.PrototypeSetup;

namespace ProjectZ.Editor
{
    /// <summary>
    /// Turns <see cref="BodyModel"/> into meshes with bones and dresses the player, zombies and animals.
    /// It replaces the "Body" child each time, so a changed model reaches prefabs that already exist.
    /// </summary>
    internal static class FigureBuilder
    {
        private const string Models = Root + "/Models";

        internal static void DressZombies()
        {
            // Every shape and its clothes. Those in uniform are rare.
            (ZombieLook Look, string Outfit, string Pockets)[] people =
            {
                (ZombieLook.Man, "Zombie1", "Zombie"), (ZombieLook.Woman, "Zombie6", "Zombie"), (ZombieLook.Hoodie, "Zombie3", "Zombie"),
                (ZombieLook.Suit, "ZombieSuit", "Zombie"), (ZombieLook.Woman, "Zombie2", "Zombie"), (ZombieLook.Man, "Zombie5", "Zombie"),
                (ZombieLook.Cop, "ZombieCop", "Cop"), (ZombieLook.Man, "Zombie4", "Zombie"), (ZombieLook.Worker, "ZombieWorker", "Zombie"),
                (ZombieLook.Hoodie, "Zombie5", "Zombie"), (ZombieLook.Man, "Zombie2", "Zombie"), (ZombieLook.Woman, "Zombie4", "Zombie"),
                (ZombieLook.Medic, "ZombieMedic", "Medic"), (ZombieLook.Man, "Zombie3", "Zombie")
            };
            DressZombie("Zombie", people);
            DressZombie("Runner", (ZombieLook.Hoodie, "Runner", "Zombie"));
            DressZombie("Screamer", (ZombieLook.Screamer, "Screamer", "Zombie"));
            DressZombie("Stalker", (ZombieLook.Stalker, "Stalker", "Zombie"));
            DressZombie("Lurker", (ZombieLook.Lurker, "Lurker", "Zombie"));
            DressZombie("Tank", (ZombieLook.Brute, "Tank", "Cop"));
            DressZombie("Bloater", (ZombieLook.Bloated, "Bloater", null));
        }

        private static void DressZombie(string prefab, params (ZombieLook Look, string Outfit, string Pockets)[] people)
        {
            BodyModel model = null;
            Mesh[] bodies = people.Select(one => SaveMesh($"Zombie{one.Look}", BodyModel.Zombie(one.Look), out model)).ToArray();
            DressPrefab(prefab, model, bodies, people.Select(one => one.Outfit).ToArray());
            // Nothing is left of one that bursts.
            if (people[0].Pockets != null) FillPockets(prefab, people.Select(one => one.Pockets).ToArray());
        }

        internal static void DressAnimals()
        {
            foreach (Species species in new[] { Species.Boar, Species.Leopard, Species.Snake, Species.Rabbit })
            {
                Mesh mesh = SaveMesh(species.ToString(), BodyModel.Animal(species, false), out BodyModel model);
                DressPrefab(species.ToString(), model, new[] { mesh }, species.ToString());
            }

            foreach (Species species in new[] { Species.Deer, Species.Wolf, Species.Bear })
            {
                foreach (string kind in new[] { "", "Infected" })
                {
                    string name = kind + species;
                    Mesh mesh = SaveMesh(name, BodyModel.Animal(species, kind.Length > 0), out BodyModel model);
                    DressPrefab(name, model, new[] { mesh }, name);
                }
            }
        }

        internal static void ShapeWeapons()
        {
            foreach (string name in new[]
            {
                "Pistol", "Shotgun", "Smg", "HuntingRifle", "AssaultRifle", "Knife", "Machete", "SpikedBat", "Axe", "SniperRifle", "Chainsaw", "CrashAxe", "Crowbar", "Extinguisher", "Wrench"
            })
            {
                Mesh mesh = SaveWeapon(name);
                Set(AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{Root}/Configs/{name}.asset"),
                    "<Model>k__BackingField", mesh);
            }

            foreach ((string name, string ammo) in new[]
            {
                ("Pistol", "PistolMagazine"), ("Smg", "SmgMagazine"), ("AssaultRifle", "RifleMagazine"), ("Shotgun", "Shell"),
                ("HuntingRifle", "Cartridges"), ("SniperRifle", "Cartridges"), ("Chainsaw", "FuelCan")
            })
            {
                Set(AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{Root}/Configs/{name}.asset"), "<AmmoModel>k__BackingField", SaveWeapon(ammo));
            }
        }

        /// <summary>What is seen in the hand and in the air.</summary>
        internal static void ShapeThrown(params ItemConfig[] items)
        {
            foreach (ItemConfig item in items) Set(item, "<Model>k__BackingField", SaveWeapon(item.name));
        }

        /// <summary>What lies on the ground after somebody dropped it. Weapons and what is thrown have a model already.</summary>
        internal static void ShapeThings()
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(ItemConfig)}", new[] { $"{Root}/Configs" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (item.Weapon != null || item.Throws != Core.ThrowKind.None) continue;
                Mesh mesh = LoadOrCreateMesh($"Thing{item.name}");
                TownBuilder.Fill(mesh, BodyModel.Thing(item.name));
                EditorUtility.SetDirty(mesh);
                Set(item, "<Model>k__BackingField", mesh);
            }
        }

        internal static Material ThingMaterial() => Outfit("Things");

        /// <summary>The colours of weapons and of what is thrown.</summary>
        internal static Material HeldMaterial() => Outfit("Weapon");

        internal static Mesh SaveWeapon(string name)
        {
            Mesh mesh = LoadOrCreateMesh($"Weapon{name}");
            TownBuilder.Fill(mesh, BodyModel.Weapon(name));
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Dresses the player of the open scene, and puts a weapon in the hand.</summary>
        internal static void DressPlayer(GameObject player)
        {
            // What the first version had.
            foreach (string old in new[] { "Gun", "Body", "Weapon", "Ammo", "Torch", "Flash", "Fuel Can" })
            {
                Transform part = player.transform.Find(old);
                if (part != null) Object.DestroyImmediate(part.gameObject);
            }

            Mesh mesh = SaveMesh("Player", BodyModel.Human(), out BodyModel model);
            Transform body = Child(player.transform, "Body", Vector3.zero);
            Figure figure = Build(body, model, mesh, Outfit("Player1"));
            // On the same bones, so that it moves with the body.
            Object[] gear = BodyModel.GearNames.Select(name =>
            {
                Mesh shape = SaveMesh($"Gear{name}", BodyModel.Gear(name), out _);
                var piece = Child(body, name, Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
                var skin = (SkinnedMeshRenderer)figure.Skin;
                piece.sharedMesh = shape;
                piece.bones = skin.bones;
                piece.rootBone = skin.rootBone;
                piece.sharedMaterial = Outfit($"Gear{name}");
                piece.localBounds = skin.localBounds;
                piece.enabled = false;
                return (Object)piece;
            }).ToArray();

            MeshFilter weapon = CreateHeld(player.transform, "Weapon");
            MeshFilter ammo = CreateHeld(player.transform, "Ammo");
            ammo.gameObject.SetActive(false);
            MeshFilter torch = CreateHeld(player.transform, "Torch");
            torch.sharedMesh = SaveWeapon("Torch");

            var view = body.gameObject.AddComponent<PlayerFigure>();
            Set(view, "character", player.GetComponent<PlayerCharacter>());
            Set(view, "weapon", weapon);
            Set(view, "ammo", ammo);
            Set(view, "torch", torch.transform);
            MeshFilter can = CreateHeld(player.transform, "Fuel Can");
            can.sharedMesh = SaveWeapon("JerryCan");
            MeshFilter stream = CreateHeld(can.transform, "Fuel");
            stream.sharedMesh = SaveWeapon("FuelStream");
            // At the spout of the can, see BodyModel.
            stream.transform.localPosition = new Vector3(BodyModel.Spout.X, BodyModel.Spout.Y, BodyModel.Spout.Z);
            can.gameObject.SetActive(false);
            Set(view, "fuelCan", can.transform);
            Set(view, "fuelStream", stream.transform);
            Set(view, "gear", gear);
            Set(view, "flash", CreateFlash(player.transform));
            Set(view, "outfits", Enumerable.Range(1, 4).Select(number => (Object)Outfit($"Player{number}")).Concat(Enumerable.Range(1, Core.RoleTraits.Count - 1).Select(role => (Object)Outfit($"Role{role}"))).ToArray());
        }

        /// <summary>The fire in front of a gun, with the light that it throws around.</summary>
        private static GameObject CreateFlash(Transform parent)
        {
            Transform flash = Child(parent, "Flash", Vector3.zero);
            Mesh mesh = LoadOrCreateMesh("WeaponFlash");
            TownBuilder.Fill(mesh, BodyModel.MuzzleFlash());
            EditorUtility.SetDirty(mesh);
            flash.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = flash.gameObject.AddComponent<MeshRenderer>();
            look.sharedMaterial = CreateMaterial("Tracer", new Color(1f, 0.85f, 0.4f), "Universal Render Pipeline/Unlit");
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var glow = flash.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.75f, 0.4f);
            glow.range = 8f;
            glow.intensity = 25f;
            flash.gameObject.SetActive(false);
            return flash.gameObject;
        }

        private static MeshFilter CreateHeld(Transform parent, string name)
        {
            Transform held = Child(parent, name, Vector3.zero);
            var look = held.gameObject.AddComponent<MeshRenderer>();
            look.sharedMaterial = Outfit("Weapon");
            // It is right in front of the flashlight and would darken half of the beam.
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return held.gameObject.AddComponent<MeshFilter>();
        }

        private static void DressPrefab(string name, BodyModel model, Mesh[] bodies, params string[] outfits)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform old = root.transform.Find("Body");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Transform body = Child(root.transform, "Body", Vector3.zero);
                Material[] clothes = outfits.Select(Outfit).ToArray();
                Figure figure = Build(body, model, bodies[0], clothes[0]);

                var view = root.GetComponent<ZombieView>();
                Set(view, "body", body);
                Set(view, "figure", figure);
                Set(view, "bodies", bodies.Select(shape => (Object)shape).ToArray());
                Set(view, "outfits", clothes.Select(material => (Object)material).ToArray());
                var serialized = new SerializedObject(view);
                Property(serialized, "deadAngles").vector3Value =
                    model.IsAnimal ? new Vector3(0f, 0f, 90f) : new Vector3(-90f, 0f, 0f);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Lets a dead one be searched. The loot tables have to exist by now.</summary>
        private static void FillPockets(string name, params string[] tables)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.transform.Find("Pockets") == null)
                {
                    Transform place = Child(root.transform, "Pockets", Vector3.zero);
                    place.gameObject.AddComponent<BoxCollider>().isTrigger = true;
                    var serialized = new SerializedObject(place.gameObject.AddComponent<Carcass>());
                    Property(serialized, "verb").stringValue = "Search the body";
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                // Some fall on their back and some on their face.
                Transform body = root.transform.Find("Pockets");
                body.localPosition = Vector3.up * 0.5f;
                body.GetComponent<BoxCollider>().size = new Vector3(1.2f, 1f, 3.4f);
                Set(root.GetComponent<ZombieController>(), "pockets", tables
                    .Select(table => (Object)AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Configs/{table}Pockets.asset")).ToArray());
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Figure Build(Transform body, BodyModel model, Mesh mesh, Material material)
        {
            var bones = new Transform[BodyPose.BoneCount];
            for (int i = 0; i < bones.Length; i++) bones[i] = new GameObject(((Bone)i).ToString()).transform;
            for (int i = 0; i < bones.Length; i++)
            {
                Bone parent = model.ParentOf((Bone)i);
                Vector3 at = PlaceOf(model, (Bone)i);
                bones[i].SetParent(i == 0 ? body : bones[(int)parent], false);
                bones[i].localPosition = i == 0 ? at : at - PlaceOf(model, parent);
            }

            var skin = Child(body, "Skin", Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.sharedMaterial = material;
            // Large enough for every pose, because it is not measured again while it moves.
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 3f);

            var figure = body.gameObject.AddComponent<Figure>();
            Set(figure, "bones", bones.Select(bone => (Object)bone).ToArray());
            Set(figure, "skin", skin);
            var serialized = new SerializedObject(figure);
            Property(serialized, "isAnimal").boolValue = model.IsAnimal;
            Property(serialized, "thigh").floatValue = model.Thigh;
            Property(serialized, "shin").floatValue = model.Shin;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return figure;
        }

        private static Vector3 PlaceOf(BodyModel model, Bone bone)
        {
            (float x, float y, float z) = model.Joints[(int)bone];
            return new Vector3(x, y, z);
        }

        private static Mesh SaveMesh(string name, BodyModel source, out BodyModel model)
        {
            model = source;
            Mesh mesh = LoadOrCreateMesh(name);
            TownBuilder.Fill(mesh, source.Shape);
            // Every corner follows exactly one bone.
            mesh.boneWeights = source.Weights
                .Select(bone => new BoneWeight { boneIndex0 = (int)bone, weight0 = 1f }).ToArray();
            mesh.bindposes = Enumerable.Range(0, BodyPose.BoneCount)
                .Select(bone => Matrix4x4.Translate(-PlaceOf(source, (Bone)bone))).ToArray();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>The same file each time, so that everything that uses it keeps its link.</summary>
        internal static Mesh LoadOrCreateMesh(string name)
        {
            if (!AssetDatabase.IsValidFolder(Models)) AssetDatabase.CreateFolder(Root, "Models");
            string path = $"{Models}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>All outfits share one small texture with a row for each.</summary>
        private static Material Outfit(string name)
        {
            Material material = CreateMaterial($"Outfit{name}", Color.white);
            material.SetFloat("_Smoothness", 0.1f);
            material.SetTexture("_BaseMap", Palette());
            material.SetTextureOffset("_BaseMap", new Vector2(0f, Outfits.Find(name) / (float)Outfits.Rows));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Palette()
        {
            string path = $"{Models}/Palette.asset";
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            // From before there were so many outfits. All of them are dressed again now, so nothing keeps the old one.
            if (palette != null && palette.height != Outfits.Rows)
            {
                AssetDatabase.DeleteAsset(path);
                palette = null;
            }

            if (palette == null)
            {
                palette = new Texture2D(BodyModel.Dyes, Outfits.Rows, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                AssetDatabase.CreateAsset(palette, path);
            }

            for (int row = 0; row < Outfits.Count; row++)
            {
                for (int dye = 0; dye < BodyModel.Dyes; dye++)
                {
                    (byte r, byte g, byte b) = Outfits.ColorOf(row, dye);
                    palette.SetPixel(dye, row, new Color32(r, g, b, 255));
                }
            }

            palette.Apply();
            EditorUtility.SetDirty(palette);
            return palette;
        }
    }
}
