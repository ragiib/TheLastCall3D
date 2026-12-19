#if UNITY_EDITOR
using System.Collections.Generic;
using TheLastCall.Audio;
using TheLastCall.Core;
using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using TheLastCall.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools
{
    public static class HouseBuilder
    {
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string ScenePath = SceneFolder + "/House_Ch1.unity";
        private const string MaterialsFolder = "Assets/_Project/Materials";
        private const string ItemsFolder = "Assets/_Project/Data/Items";
        private const string HouseKeyAssetPath = ItemsFolder + "/Item_HouseKey.asset";
        private const string RootPrefix = "House_";

        private const float WallThickness = 0.2f;
        private const float WallHeight = 3.0f;
        private const float SlabThickness = 0.2f;
        private const float FirstFloorY = 3.2f;
        private const float DoorWidth = 1.0f;
        private const float DoorHeight = 2.1f;

        private struct WallOpening
        {
            public float CenterOffset;
            public float Width;
            public float BottomOffset;
            public float Height;

            public WallOpening(float centerOffset, float width, float bottomOffset, float height)
            {
                CenterOffset = centerOffset;
                Width = width;
                BottomOffset = bottomOffset;
                Height = height;
            }
        }

        private class MaterialPalette
        {
            public Material Wall;
            public Material Floor;
            public Material Trim;
            public Material Ground;
            public Material Paper;
            public Material Brass;
            public Material PhotoA;
            public Material PhotoB;
            public Material PhotoC;
            public Material PhotoAlt;
        }

        [MenuItem("TheLastCall/Build House Chapter 1")]
        public static void BuildHouseChapter1()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before running this menu item.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolderExists(SceneFolder);
            EnsureFolderExists(MaterialsFolder);
            EnsureFolderExists(ItemsFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            MaterialPalette palette = LoadOrCreateMaterials();
            ItemData houseKey = GetOrCreateHouseKeyAsset();

            GameObject geometryRoot = new GameObject(RootPrefix + "Geometry");
            GameObject propsRoot = new GameObject(RootPrefix + "Props");
            GameObject lightsRoot = new GameObject(RootPrefix + "Lights");
            GameObject triggersRoot = new GameObject(RootPrefix + "Triggers");

            // Slabs & Porch
            BuildGroundAndExterior(geometryRoot.transform, palette);
            BuildSlabsAndPorch(geometryRoot.transform, palette);

            // Ground floor walls & doors
            Door frontDoor = BuildGroundFloorWalls(geometryRoot.transform, palette);

            // Staircase (16 steps * 0.2 m = 3.2 m exact)
            BuildStaircase(geometryRoot.transform, palette);

            // First floor walls & doors (including locked landing door)
            BuildFirstFloorWalls(geometryRoot.transform, palette, houseKey);

            // Props
            BuildKitchenCabinetWithKey(propsRoot.transform, palette, houseKey);
            BuildLivingRoomProps(propsRoot.transform, palette);
            BuildFrozenClock(propsRoot.transform, palette);
            BuildFamilyPhotos(propsRoot.transform, palette);
            BuildBedroomBeds(propsRoot.transform, palette);

            // Lighting, Fog & Moonlight
            Light moonLight = ConfigureAtmosphereLighting(lightsRoot.transform);

            // Player
            GameObject player = CreatePlayer(new Vector3(-1.0f, 0.05f, -2.5f));

            // Systems & Opening Sequence
            Transform hallStartPoint = CreateMarker(triggersRoot.transform, RootPrefix + "HallStartPoint", new Vector3(-1.0f, 0.05f, 1.5f));
            Transform footstepSource = CreateMarker(triggersRoot.transform, RootPrefix + "FootstepSource", new Vector3(-2.0f, 4.0f, 4.0f));

            GameObject systemsRoot = new GameObject(RootPrefix + "Systems");
            WeatherSystem weather = systemsRoot.AddComponent<WeatherSystem>();
            SerializedObject serializedWeather = new SerializedObject(weather);
            serializedWeather.FindProperty("mainDirectionalLight").objectReferenceValue = moonLight;
            serializedWeather.ApplyModifiedPropertiesWithoutUndo();

            systemsRoot.AddComponent<EventDirector>();

            SequenceRunner runner = systemsRoot.AddComponent<SequenceRunner>();

            SequenceTrigger openingTrigger = CreateSequenceTrigger(
                triggersRoot.transform,
                RootPrefix + "OpeningTrigger",
                new Vector3(-1.0f, 1.5f, 2.0f),
                new Vector3(3.6f, 3.0f, 2.4f),
                runner,
                "opening");

            CreateSequenceTrigger(
                triggersRoot.transform,
                RootPrefix + "LandingTrigger",
                new Vector3(-5.0f, FirstFloorY + 1.5f, 7.2f),
                new Vector3(2.2f, 3.0f, 2.4f),
                runner,
                "landing");

            SerializedObject serializedRunner = new SerializedObject(runner);
            serializedRunner.FindProperty("frontDoor").objectReferenceValue = frontDoor;
            serializedRunner.FindProperty("upstairsFootstepTarget").objectReferenceValue = footstepSource;
            serializedRunner.FindProperty("playerTransform").objectReferenceValue = player.transform;
            serializedRunner.FindProperty("hallStartPoint").objectReferenceValue = hallStartPoint;
            serializedRunner.FindProperty("openingTrigger").objectReferenceValue = openingTrigger;
            serializedRunner.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            if (EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.Log(
                    "[HouseBuilder] House_Ch1 built successfully: 2-story blockout (12x11 m), porch, 16-step staircase, " +
                    "Living Room (clock 3:17, 3 photos + swap alt, note, sofa, table), Kitchen (drawer + Item_HouseKey), " +
                    "Landing (locked door -> Bedroom_A, Bedroom_B, Bathroom), opening sequence & triggers.");
            }
            else
            {
                Debug.LogError($"[HouseBuilder] Failed to save scene to '{ScenePath}'.");
            }
        }

        private static void BuildGroundAndExterior(Transform parent, MaterialPalette palette)
        {
            GameObject exterior = new GameObject("Exterior");
            exterior.transform.SetParent(parent, false);

            // Ground slightly below porch/floor top (0.0) to avoid Z-fighting.
            CreateBox("Exterior_Ground", exterior.transform, new Vector3(0.0f, -0.12f, 5.0f), new Vector3(100.0f, 0.2f, 100.0f), palette.Ground);

            // Low perimeter boundary walls so the player cannot leave the yard.
            CreateBox("Boundary_South", exterior.transform, new Vector3(0.0f, 1.25f, -22.0f), new Vector3(64.0f, 2.5f, 0.5f), palette.Ground);
            CreateBox("Boundary_North", exterior.transform, new Vector3(0.0f, 1.25f, 32.0f), new Vector3(64.0f, 2.5f, 0.5f), palette.Ground);
            CreateBox("Boundary_West", exterior.transform, new Vector3(-32.0f, 1.25f, 5.0f), new Vector3(0.5f, 2.5f, 54.0f), palette.Ground);
            CreateBox("Boundary_East", exterior.transform, new Vector3(32.0f, 1.25f, 5.0f), new Vector3(0.5f, 2.5f, 54.0f), palette.Ground);

            Vector3[] treePositions =
            {
                new Vector3(-14.0f, 4.5f, -9.0f),
                new Vector3(-10.5f, 5.0f, -13.0f),
                new Vector3(11.0f, 4.8f, -11.0f),
                new Vector3(15.5f, 5.2f, -4.0f),
                new Vector3(-16.0f, 5.5f, 3.0f),
                new Vector3(-14.5f, 4.6f, 14.0f),
                new Vector3(-7.0f, 5.0f, 19.0f),
                new Vector3(1.5f, 5.4f, 21.0f),
                new Vector3(10.0f, 4.9f, 18.0f),
                new Vector3(16.0f, 5.3f, 11.0f),
                new Vector3(18.0f, 4.7f, 2.0f),
                new Vector3(-20.0f, 6.0f, 9.0f)
            };

            for (int i = 0; i < treePositions.Length; i++)
            {
                GameObject tree = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tree.name = $"Tree_{i:00}";
                tree.transform.SetParent(exterior.transform, false);
                tree.transform.position = treePositions[i];
                tree.transform.localScale = new Vector3(0.9f + ((i % 3) * 0.25f), treePositions[i].y, 0.9f + ((i % 3) * 0.25f));
                tree.GetComponent<Renderer>().sharedMaterial = palette.Trim;
            }
        }

        private static void BuildSlabsAndPorch(Transform parent, MaterialPalette palette)
        {
            // Ground floor slab: X [-6, +6], Z [0, 11], top at y = 0.0
            CreateBox("GroundFloor_Slab", parent, new Vector3(0.0f, -SlabThickness * 0.5f, 5.5f), new Vector3(12.2f, SlabThickness, 11.2f), palette.Floor);

            // Front porch slab & roof centered near front door (X = -1.0)
            CreateBox("Porch_Slab", parent, new Vector3(-1.0f, -SlabThickness * 0.5f, -1.75f), new Vector3(6.0f, SlabThickness, 3.5f), palette.Floor);
            CreateBox("Porch_Roof", parent, new Vector3(-1.0f, 3.1f, -1.75f), new Vector3(6.2f, SlabThickness, 3.7f), palette.Trim);
            CreateBox("Porch_Pillar_Left", parent, new Vector3(-3.8f, 1.5f, -3.3f), new Vector3(0.22f, 3.0f, 0.22f), palette.Trim);
            CreateBox("Porch_Pillar_Right", parent, new Vector3(1.8f, 1.5f, -3.3f), new Vector3(0.22f, 3.0f, 0.22f), palette.Trim);

            // First floor slab (y: [3.0, 3.2]), split around stairwell cutout X [-6, -4], Z [0, 5.5]
            CreateBox("FirstFloor_North", parent, new Vector3(0.0f, FirstFloorY - (SlabThickness * 0.5f), 8.25f), new Vector3(12.2f, SlabThickness, 5.7f), palette.Floor);
            CreateBox("FirstFloor_East", parent, new Vector3(1.0f, FirstFloorY - (SlabThickness * 0.5f), 2.75f), new Vector3(10.2f, SlabThickness, 5.5f), palette.Floor);

            // Roof slab (y: [6.2, 6.4])
            CreateBox("Roof_Slab", parent, new Vector3(0.0f, FirstFloorY + WallHeight + (SlabThickness * 0.5f), 5.5f), new Vector3(12.4f, SlabThickness, 11.4f), palette.Trim);
        }

        private static Door BuildGroundFloorWalls(Transform parent, MaterialPalette palette)
        {
            GameObject group = new GameObject("GroundFloor_Walls");
            group.transform.SetParent(parent, false);

            // South exterior wall (Z = 0)
            BuildWallWithOpenings(group.transform, "GF_Wall_South", new Vector3(-6.0f, 0.0f, 0.0f), new Vector3(6.0f, 0.0f, 0.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(5.0f, DoorWidth, 0.0f, DoorHeight),  // Front door at X = -1.0
                    new WallOpening(9.5f, 1.6f, 0.9f, 1.2f)              // Front window at X = +3.5
                });
            Door frontDoor = PlaceDoor("House_FrontDoor", group.transform, new Vector3(-1.0f, 0.0f, 0.0f), 0.0f, palette.Trim, startOpen: true, openAngle: -100.0f);

            // North exterior wall (Z = 11)
            BuildWallWithOpenings(group.transform, "GF_Wall_North", new Vector3(-6.0f, 0.0f, 11.0f), new Vector3(6.0f, 0.0f, 11.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(3.0f, 1.6f, 0.9f, 1.2f),  // Living Room window at X = -3.0
                    new WallOpening(9.5f, 1.6f, 0.9f, 1.2f)   // Kitchen window at X = +3.5
                });

            // West exterior wall (X = -6)
            BuildWallWithOpenings(group.transform, "GF_Wall_West", new Vector3(-6.0f, 0.0f, 0.0f), new Vector3(-6.0f, 0.0f, 11.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(8.2f, 1.6f, 0.9f, 1.2f)   // Living Room window at Z = 8.2
                });

            // East exterior wall (X = +6)
            BuildWallWithOpenings(group.transform, "GF_Wall_East", new Vector3(6.0f, 0.0f, 0.0f), new Vector3(6.0f, 0.0f, 11.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(2.6f, 1.6f, 0.9f, 1.2f),  // Side hall window
                    new WallOpening(8.2f, 1.6f, 0.9f, 1.2f)   // Kitchen window
                });

            // Stairwell divider wall (X = -4, Z: 0 -> 5.5) with wide entrance at bottom
            BuildWallWithOpenings(group.transform, "GF_Wall_StairDivider", new Vector3(-4.0f, 0.0f, 0.0f), new Vector3(-4.0f, 0.0f, 5.5f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(1.0f, 1.6f, 0.0f, 2.4f)   // Open access to step 0
                });

            // Front/Back divider wall (Z = 5.5, X: -4 -> +6)
            BuildWallWithOpenings(group.transform, "GF_Wall_Mid", new Vector3(-4.0f, 0.0f, 5.5f), new Vector3(6.0f, 0.0f, 5.5f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(3.0f, DoorWidth, 0.0f, DoorHeight), // Living Room door at X = -1.0
                    new WallOpening(7.5f, DoorWidth, 0.0f, DoorHeight)  // Kitchen door at X = +3.5
                });
            PlaceDoor("Door_LivingRoom", group.transform, new Vector3(-1.0f, 0.0f, 5.5f), 0.0f, palette.Trim, startOpen: false, openAngle: -100.0f);
            PlaceDoor("Door_Kitchen", group.transform, new Vector3(3.5f, 0.0f, 5.5f), 0.0f, palette.Trim, startOpen: false, openAngle: -100.0f);

            // Living Room / Kitchen divider (X = +0.5, Z: 5.5 -> 11)
            BuildWallWithOpenings(group.transform, "GF_Wall_LivingKitchen", new Vector3(0.5f, 0.0f, 5.5f), new Vector3(0.5f, 0.0f, 11.0f), WallHeight, palette.Wall, null);

            // Entrance Hall / Side Hallway divider (X = +1.8, Z: 0 -> 5.5) with open arch
            BuildWallWithOpenings(group.transform, "GF_Wall_HallArch", new Vector3(1.8f, 0.0f, 0.0f), new Vector3(1.8f, 0.0f, 5.5f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(2.8f, 1.4f, 0.0f, 2.3f)
                });

            return frontDoor;
        }

        private static void BuildStaircase(Transform parent, MaterialPalette palette)
        {
            const int stepCount = 16;
            const float stepHeight = 0.2f;
            const float stepDepth = 0.28f;
            const float stairWidth = 1.8f;
            const float startZ = 1.02f;
            const float centerX = -5.0f;

            GameObject stairs = new GameObject("Staircase");
            stairs.transform.SetParent(parent, false);

            for (int i = 0; i < stepCount; i++)
            {
                float topY = (i + 1) * stepHeight;
                float centerZ = startZ + ((i + 0.5f) * stepDepth);
                CreateBox(
                    $"Step_{i:00}",
                    stairs.transform,
                    new Vector3(centerX, topY * 0.5f, centerZ),
                    new Vector3(stairWidth, topY, stepDepth),
                    palette.Floor);
            }
        }

        private static void BuildFirstFloorWalls(Transform parent, MaterialPalette palette, ItemData houseKey)
        {
            GameObject group = new GameObject("FirstFloor_Walls");
            group.transform.SetParent(parent, false);

            // Exterior walls (baseY = FirstFloorY)
            BuildWallWithOpenings(group.transform, "FF_Wall_South", new Vector3(-6.0f, FirstFloorY, 0.0f), new Vector3(6.0f, FirstFloorY, 0.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(10.0f, 1.4f, 1.0f, 1.1f) // Bathroom window
                });
            BuildWallWithOpenings(group.transform, "FF_Wall_North", new Vector3(-6.0f, FirstFloorY, 11.0f), new Vector3(6.0f, FirstFloorY, 11.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(6.0f, 1.6f, 0.9f, 1.2f)  // Bedroom_A window
                });
            BuildWallWithOpenings(group.transform, "FF_Wall_West", new Vector3(-6.0f, FirstFloorY, 0.0f), new Vector3(-6.0f, FirstFloorY, 11.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(8.2f, 1.6f, 0.9f, 1.2f)  // Landing window
                });
            BuildWallWithOpenings(group.transform, "FF_Wall_East", new Vector3(6.0f, FirstFloorY, 0.0f), new Vector3(6.0f, FirstFloorY, 11.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(8.2f, 1.6f, 0.9f, 1.2f)  // Bedroom_B window
                });

            // Stairwell guard wall (X = -4, Z: 0 -> 5.5)
            BuildWallWithOpenings(group.transform, "FF_Wall_StairGuard", new Vector3(-4.0f, FirstFloorY, 0.0f), new Vector3(-4.0f, FirstFloorY, 5.5f), WallHeight, palette.Wall, null);

            // Top of stairs wall with locked Landing Door (Z = 5.5, X: -6 -> -4)
            BuildWallWithOpenings(group.transform, "FF_Wall_LandingDoor", new Vector3(-6.0f, FirstFloorY, 5.5f), new Vector3(-4.0f, FirstFloorY, 5.5f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(1.0f, DoorWidth, 0.0f, DoorHeight)
                });
            Door landingDoor = PlaceDoor("House_LandingDoor", group.transform, new Vector3(-5.0f, FirstFloorY, 5.5f), 0.0f, palette.Trim, startOpen: false, openAngle: -100.0f);
            SerializedObject serializedLanding = new SerializedObject(landingDoor);
            serializedLanding.FindProperty("isLocked").boolValue = true;
            serializedLanding.FindProperty("requiredItem").objectReferenceValue = houseKey;
            serializedLanding.FindProperty("lockedMessage").stringValue = "It's locked.";
            serializedLanding.ApplyModifiedPropertiesWithoutUndo();

            // Upper floor mid wall (Z = 5.5, X: -4 -> +6): Landing arch + Bedroom_B door
            BuildWallWithOpenings(group.transform, "FF_Wall_Mid", new Vector3(-4.0f, FirstFloorY, 5.5f), new Vector3(6.0f, FirstFloorY, 5.5f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(1.0f, 1.4f, 0.0f, 2.3f),             // Arch from Landing to Upper Hallway
                    new WallOpening(7.5f, DoorWidth, 0.0f, DoorHeight)   // Bedroom_B door at X = +3.5
                });
            PlaceDoor("Door_Bedroom_B", group.transform, new Vector3(3.5f, FirstFloorY, 5.5f), 0.0f, palette.Trim, startOpen: false, openAngle: -100.0f);

            // Landing / Bedroom_A wall (X = -2, Z: 5.5 -> 11)
            BuildWallWithOpenings(group.transform, "FF_Wall_BedroomA", new Vector3(-2.0f, FirstFloorY, 5.5f), new Vector3(-2.0f, FirstFloorY, 11.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(2.0f, DoorWidth, 0.0f, DoorHeight)   // Bedroom_A door at Z = 7.5
                });
            PlaceDoor("Door_Bedroom_A", group.transform, new Vector3(-2.0f, FirstFloorY, 7.5f), 90.0f, palette.Trim, startOpen: false, openAngle: -100.0f);

            // Bedroom_A / Bedroom_B divider (X = +2, Z: 5.5 -> 11)
            BuildWallWithOpenings(group.transform, "FF_Wall_BedroomAB", new Vector3(2.0f, FirstFloorY, 5.5f), new Vector3(2.0f, FirstFloorY, 11.0f), WallHeight, palette.Wall, null);

            // Bathroom walls (X: [+2, +6], Z: [0, 3])
            BuildWallWithOpenings(group.transform, "FF_Wall_BathroomWest", new Vector3(2.0f, FirstFloorY, 0.0f), new Vector3(2.0f, FirstFloorY, 3.0f), WallHeight, palette.Wall, null);
            BuildWallWithOpenings(group.transform, "FF_Wall_BathroomNorth", new Vector3(2.0f, FirstFloorY, 3.0f), new Vector3(6.0f, FirstFloorY, 3.0f), WallHeight, palette.Wall,
                new List<WallOpening>
                {
                    new WallOpening(1.5f, DoorWidth, 0.0f, DoorHeight)   // Bathroom door at X = +3.5
                });
            PlaceDoor("Door_Bathroom", group.transform, new Vector3(3.5f, FirstFloorY, 3.0f), 0.0f, palette.Trim, startOpen: false, openAngle: 100.0f);
        }

        private static void BuildKitchenCabinetWithKey(Transform parent, MaterialPalette palette, ItemData houseKey)
        {
            GameObject cabinet = new GameObject("Kitchen_Cabinet");
            cabinet.transform.SetParent(parent, false);
            cabinet.transform.position = new Vector3(4.5f, 0.0f, 9.6f);
            cabinet.transform.rotation = Quaternion.Euler(0.0f, 180.0f, 0.0f); // faces -Z toward kitchen center

            CreateBox("Cabinet_Body", cabinet.transform, new Vector3(0.0f, 0.425f, 0.0f), new Vector3(1.1f, 0.85f, 0.6f), palette.Trim);

            GameObject drawerRoot = new GameObject("Cabinet_Drawer");
            drawerRoot.transform.SetParent(cabinet.transform, false);
            drawerRoot.transform.localPosition = new Vector3(0.0f, 0.72f, 0.3f);

            GameObject slide = new GameObject("Drawer_Slide");
            slide.transform.SetParent(drawerRoot.transform, false);

            CreateBox("Drawer_Front", slide.transform, new Vector3(0.0f, 0.0f, 0.04f), new Vector3(0.92f, 0.14f, 0.08f), palette.Floor);
            CreateBox("Drawer_Tray", slide.transform, new Vector3(0.0f, -0.09f, -0.18f), new Vector3(0.86f, 0.04f, 0.36f), palette.Floor);

            GameObject keyObj = CreateBox("Pickup_HouseKey", slide.transform, new Vector3(0.0f, -0.02f, -0.14f), new Vector3(0.12f, 0.06f, 0.24f), palette.Brass);
            Pickup pickup = keyObj.AddComponent<Pickup>();
            SerializedObject serializedPickup = new SerializedObject(pickup);
            serializedPickup.FindProperty("item").objectReferenceValue = houseKey;
            serializedPickup.FindProperty("flagToSet").stringValue = StoryFlags.KeyFound;
            serializedPickup.ApplyModifiedPropertiesWithoutUndo();

            Drawer drawer = drawerRoot.AddComponent<Drawer>();
            SerializedObject serializedDrawer = new SerializedObject(drawer);
            serializedDrawer.FindProperty("slidingPart").objectReferenceValue = slide.transform;
            serializedDrawer.FindProperty("openOffset").vector3Value = new Vector3(0.0f, 0.0f, 0.42f);
            serializedDrawer.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildLivingRoomProps(Transform parent, MaterialPalette palette)
        {
            GameObject lr = new GameObject("LivingRoom_Props");
            lr.transform.SetParent(parent, false);

            // Table & chairs
            CreateBox("Living_TableTop", lr.transform, new Vector3(-2.5f, 0.76f, 8.2f), new Vector3(1.5f, 0.08f, 1.0f), palette.Trim);
            CreateBox("Living_TableLeg_0", lr.transform, new Vector3(-3.15f, 0.38f, 7.8f), new Vector3(0.1f, 0.76f, 0.1f), palette.Trim);
            CreateBox("Living_TableLeg_1", lr.transform, new Vector3(-1.85f, 0.38f, 7.8f), new Vector3(0.1f, 0.76f, 0.1f), palette.Trim);
            CreateBox("Living_TableLeg_2", lr.transform, new Vector3(-3.15f, 0.38f, 8.6f), new Vector3(0.1f, 0.76f, 0.1f), palette.Trim);
            CreateBox("Living_TableLeg_3", lr.transform, new Vector3(-1.85f, 0.38f, 8.6f), new Vector3(0.1f, 0.76f, 0.1f), palette.Trim);

            CreateBox("Living_Chair_A", lr.transform, new Vector3(-2.5f, 0.25f, 7.3f), new Vector3(0.45f, 0.5f, 0.45f), palette.Floor);
            CreateBox("Living_Chair_B", lr.transform, new Vector3(-2.5f, 0.25f, 9.1f), new Vector3(0.45f, 0.5f, 0.45f), palette.Floor);

            // Readable Note on table
            GameObject noteObj = CreateBox("Living_Note", lr.transform, new Vector3(-2.5f, 0.815f, 8.2f), new Vector3(0.28f, 0.03f, 0.36f), palette.Paper);
            ReadableNote note = noteObj.AddComponent<ReadableNote>();
            SerializedObject serializedNote = new SerializedObject(note);
            serializedNote.FindProperty("title").stringValue = "[PLACEHOLDER] Note";
            serializedNote.FindProperty("body").stringValue = "[PLACEHOLDER] note text";
            serializedNote.FindProperty("flagToSet").stringValue = StoryFlags.NoteRead_1;
            serializedNote.ApplyModifiedPropertiesWithoutUndo();

            // Sofa block
            CreateBox("Living_Sofa_Seat", lr.transform, new Vector3(-4.9f, 0.25f, 8.0f), new Vector3(0.9f, 0.5f, 2.2f), palette.Trim);
            CreateBox("Living_Sofa_Back", lr.transform, new Vector3(-5.25f, 0.65f, 8.0f), new Vector3(0.2f, 0.6f, 2.2f), palette.Trim);
        }

        private static void BuildFrozenClock(Transform parent, MaterialPalette palette)
        {
            // Mounted on North Living Room wall (Z = 10.9 inner face), facing -Z (so looking at +Z sees right-side-up clock).
            GameObject clock = new GameObject(RootPrefix + "Clock_Frozen");
            clock.transform.SetParent(parent, false);
            clock.transform.position = new Vector3(-1.3f, 2.0f, 10.86f);
            clock.transform.rotation = Quaternion.identity;

            // Outer frame cylinder rotated so its flat cap faces +/-Z.
            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "Clock_Rim";
            rim.transform.SetParent(clock.transform, false);
            rim.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            rim.transform.localScale = new Vector3(0.56f, 0.035f, 0.56f);
            rim.GetComponent<Renderer>().sharedMaterial = palette.Trim;

            GameObject face = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            face.name = "Clock_Face";
            face.transform.SetParent(clock.transform, false);
            face.transform.localPosition = new Vector3(0.0f, 0.0f, -0.02f);
            face.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            face.transform.localScale = new Vector3(0.48f, 0.025f, 0.48f);
            face.GetComponent<Renderer>().sharedMaterial = palette.Paper;

            // Center pin
            GameObject pin = CreateBox("Clock_Pin", clock.transform, new Vector3(0.0f, 0.0f, -0.055f), new Vector3(0.03f, 0.03f, 0.02f), palette.Trim);
            Object.DestroyImmediate(pin.GetComponent<Collider>());

            // Hands pivoted at center; viewer looks toward +Z, so negative Z rotation turns clockwise (+Y -> +X).
            // Hour hand at 3:17 => (3 + 17/60)/12 * 360 = 98.5 degrees clockwise.
            GameObject hourPivot = new GameObject("HourHand_Pivot");
            hourPivot.transform.SetParent(clock.transform, false);
            hourPivot.transform.localPosition = new Vector3(0.0f, 0.0f, -0.05f);
            hourPivot.transform.localRotation = Quaternion.Euler(0.0f, 0.0f, -98.5f);
            GameObject hourHand = CreateBox("HourHand", hourPivot.transform, new Vector3(0.0f, 0.065f, 0.0f), new Vector3(0.022f, 0.13f, 0.012f), palette.Trim);
            Object.DestroyImmediate(hourHand.GetComponent<Collider>());

            // Minute hand at 17 min => 17/60 * 360 = 102 degrees clockwise.
            GameObject minutePivot = new GameObject("MinuteHand_Pivot");
            minutePivot.transform.SetParent(clock.transform, false);
            minutePivot.transform.localPosition = new Vector3(0.0f, 0.0f, -0.058f);
            minutePivot.transform.localRotation = Quaternion.Euler(0.0f, 0.0f, -102.0f);
            GameObject minuteHand = CreateBox("MinuteHand", minutePivot.transform, new Vector3(0.0f, 0.095f, 0.0f), new Vector3(0.014f, 0.19f, 0.012f), palette.Trim);
            Object.DestroyImmediate(minuteHand.GetComponent<Collider>());

            InspectableObject inspectable = clock.AddComponent<InspectableObject>();
            SerializedObject serializedInspect = new SerializedObject(inspectable);
            serializedInspect.FindProperty("prompt").stringValue = "Inspect clock";
            serializedInspect.FindProperty("speaker").stringValue = string.Empty;
            serializedInspect.FindProperty("subtitleText").stringValue = "[PLACEHOLDER] clock inspection text";
            serializedInspect.FindProperty("duration").floatValue = 3.5f;
            serializedInspect.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildFamilyPhotos(Transform parent, MaterialPalette palette)
        {
            GameObject photos = new GameObject("FamilyPhotos");
            photos.transform.SetParent(parent, false);

            // Three living room photos on East wall (X = 0.5 inner face at 0.4, facing -X)
            CreatePhotoFrame(photos.transform, "PhotoFrame_Living_01", new Vector3(0.37f, 1.65f, 7.0f), 90.0f, palette.Trim, palette.PhotoA, null);
            CreatePhotoFrame(photos.transform, "PhotoFrame_Living_02_Swappable", new Vector3(0.37f, 1.65f, 8.2f), 90.0f, palette.Trim, palette.PhotoB, palette.PhotoAlt);
            CreatePhotoFrame(photos.transform, "PhotoFrame_Living_03", new Vector3(0.37f, 1.65f, 9.4f), 90.0f, palette.Trim, palette.PhotoC, null);

            // One photo in Entrance Hall on East wall (X = 1.8 inner face at 1.7, facing -X)
            CreatePhotoFrame(photos.transform, "PhotoFrame_Hall_01", new Vector3(1.67f, 1.65f, 4.4f), 90.0f, palette.Trim, palette.PhotoA, null);
        }

        private static void CreatePhotoFrame(
            Transform parent,
            string name,
            Vector3 position,
            float yaw,
            Material frameMat,
            Material photoMat,
            Material altMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0.0f, yaw, 0.0f));

            // Frame faces local -Z.
            CreateBox("Frame", root.transform, Vector3.zero, new Vector3(0.56f, 0.44f, 0.04f), frameMat);

            GameObject defaultQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            defaultQuad.name = altMat != null ? "Photo_Default" : "Photo_Image";
            defaultQuad.transform.SetParent(root.transform, false);
            defaultQuad.transform.localPosition = new Vector3(0.0f, 0.0f, -0.025f);
            defaultQuad.transform.localScale = new Vector3(0.46f, 0.34f, 1.0f);
            defaultQuad.GetComponent<Renderer>().sharedMaterial = photoMat;
            Object.DestroyImmediate(defaultQuad.GetComponent<Collider>());

            if (altMat != null)
            {
                GameObject altQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                altQuad.name = RootPrefix + "Photo_Alt";
                altQuad.transform.SetParent(root.transform, false);
                altQuad.transform.localPosition = new Vector3(0.0f, 0.0f, -0.026f);
                altQuad.transform.localScale = new Vector3(0.46f, 0.34f, 1.0f);
                altQuad.GetComponent<Renderer>().sharedMaterial = altMat;
                Object.DestroyImmediate(altQuad.GetComponent<Collider>());
                altQuad.SetActive(false);

                WorldStateObject worldState = root.AddComponent<WorldStateObject>();
                SerializedObject so = new SerializedObject(worldState);
                so.FindProperty("flag").stringValue = StoryFlags.PhotoSwapTest;

                SerializedProperty showSet = so.FindProperty("showWhenSet");
                showSet.arraySize = 1;
                showSet.GetArrayElementAtIndex(0).objectReferenceValue = altQuad;

                SerializedProperty showNotSet = so.FindProperty("showWhenNotSet");
                showNotSet.arraySize = 1;
                showNotSet.GetArrayElementAtIndex(0).objectReferenceValue = defaultQuad;

                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildBedroomBeds(Transform parent, MaterialPalette palette)
        {
            BuildBed(parent, "Bedroom_A_Bed", new Vector3(0.4f, FirstFloorY, 9.6f), palette);
            BuildBed(parent, "Bedroom_B_Bed", new Vector3(4.4f, FirstFloorY, 9.6f), palette);
        }

        private static void BuildBed(Transform parent, string name, Vector3 position, MaterialPalette palette)
        {
            GameObject bed = new GameObject(name);
            bed.transform.SetParent(parent, false);
            bed.transform.position = position;

            CreateBox("Bed_Frame", bed.transform, new Vector3(0.0f, 0.2f, 0.0f), new Vector3(1.3f, 0.4f, 2.0f), palette.Trim);
            CreateBox("Bed_Mattress", bed.transform, new Vector3(0.0f, 0.48f, 0.0f), new Vector3(1.22f, 0.18f, 1.92f), palette.Paper);
            CreateBox("Bed_Headboard", bed.transform, new Vector3(0.0f, 0.55f, 0.96f), new Vector3(1.3f, 1.1f, 0.1f), palette.Trim);
        }

        private static Light ConfigureAtmosphereLighting(Transform parent)
        {
            // Cool dim moonlight angled to slash through windows during lightning flashes.
            GameObject moonObj = new GameObject("Moonlight_Directional");
            moonObj.transform.SetParent(parent, false);
            moonObj.transform.rotation = Quaternion.Euler(32.0f, -135.0f, 0.0f);

            Light moon = moonObj.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.48f, 0.58f, 0.78f, 1.0f);
            moon.intensity = 0.18f;
            moon.shadows = LightShadows.Soft;
            RenderSettings.sun = moon;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.025f, 0.03f, 0.045f, 1.0f);
            RenderSettings.ambientIntensity = 1.0f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.04f, 0.055f, 0.08f, 1.0f);
            RenderSettings.fogDensity = 0.045f;

            // Dim warm lights only in porch, entrance hall, living room, and upstairs landing.
            CreatePointLight(parent, "Light_Porch", new Vector3(-1.0f, 2.75f, -1.6f), 7.5f, 3.5f, new Color(1.0f, 0.82f, 0.56f));
            CreatePointLight(parent, "Light_EntranceHall", new Vector3(-1.0f, 2.7f, 2.4f), 8.0f, 2.2f, new Color(1.0f, 0.80f, 0.55f));
            CreatePointLight(parent, "Light_LivingRoom", new Vector3(-2.5f, 2.6f, 8.2f), 8.5f, 2.0f, new Color(1.0f, 0.78f, 0.52f));
            CreatePointLight(parent, "Light_Landing", new Vector3(-4.0f, FirstFloorY + 2.6f, 7.8f), 9.0f, 2.5f, new Color(1.0f, 0.82f, 0.58f));

            return moon;
        }

        private static void CreatePointLight(Transform parent, string name, Vector3 position, float range, float intensity, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = position;

            Light light = obj.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.None;
        }

        private static GameObject CreatePlayer(Vector3 position)
        {
            GameObject player = new GameObject("Player");
            player.transform.SetPositionAndRotation(position, Quaternion.identity);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0.0f, 0.9f, 0.0f);
            cc.stepOffset = 0.3f;

            FirstPersonController fpc = player.AddComponent<FirstPersonController>();
            InteractionController interaction = player.AddComponent<InteractionController>();
            player.AddComponent<Inventory>();
            player.AddComponent<NoteReaderUI>();
            Flashlight flashlight = player.AddComponent<Flashlight>();
            player.AddComponent<FootstepSystem>();
            player.AddComponent<TheLastCall.Core.DebugOverlay>();

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(player.transform, false);
            camObj.transform.localPosition = new Vector3(0.0f, 1.6f, 0.0f);
            camObj.transform.localRotation = Quaternion.identity;

            Camera cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            camObj.AddComponent<AudioListener>();

            SerializedObject soFpc = new SerializedObject(fpc);
            soFpc.FindProperty("cameraPivot").objectReferenceValue = camObj.transform;
            soFpc.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soInt = new SerializedObject(interaction);
            soInt.FindProperty("rayOrigin").objectReferenceValue = camObj.transform;
            soInt.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soFlash = new SerializedObject(flashlight);
            soFlash.FindProperty("lightParent").objectReferenceValue = camObj.transform;
            soFlash.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        private static Transform CreateMarker(Transform parent, string name, Vector3 position)
        {
            GameObject marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.SetPositionAndRotation(position, Quaternion.identity);
            return marker.transform;
        }

        private static SequenceTrigger CreateSequenceTrigger(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 size,
            SequenceRunner runner,
            string sequenceId)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = position;

            BoxCollider box = obj.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;

            SequenceTrigger trigger = obj.AddComponent<SequenceTrigger>();
            SerializedObject so = new SerializedObject(trigger);
            so.FindProperty("runner").objectReferenceValue = runner;
            so.FindProperty("sequenceId").stringValue = sequenceId;
            so.FindProperty("once").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            return trigger;
        }

        private static void BuildWallWithOpenings(
            Transform parent,
            string wallName,
            Vector3 start,
            Vector3 end,
            float height,
            Material material,
            List<WallOpening> openings)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length <= 0.001f)
            {
                return;
            }

            Vector3 dir = delta / length;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            GameObject wallRoot = new GameObject(wallName);
            wallRoot.transform.SetParent(parent, false);
            wallRoot.transform.SetPositionAndRotation(start, rot);

            if (openings == null || openings.Count == 0)
            {
                CreateBox("Segment_Full", wallRoot.transform, new Vector3(0.0f, height * 0.5f, length * 0.5f), new Vector3(WallThickness, height, length), material);
                return;
            }

            openings.Sort((a, b) => a.CenterOffset.CompareTo(b.CenterOffset));

            float cursor = 0.0f;
            int segIndex = 0;

            for (int i = 0; i < openings.Count; i++)
            {
                WallOpening op = openings[i];
                float opStart = Mathf.Clamp(op.CenterOffset - (op.Width * 0.5f), 0.0f, length);
                float opEnd = Mathf.Clamp(op.CenterOffset + (op.Width * 0.5f), 0.0f, length);

                if (opStart - cursor > 0.01f)
                {
                    float segLen = opStart - cursor;
                    CreateBox($"Segment_{segIndex++}", wallRoot.transform, new Vector3(0.0f, height * 0.5f, cursor + (segLen * 0.5f)), new Vector3(WallThickness, height, segLen), material);
                }

                float opWidth = opEnd - opStart;
                if (opWidth > 0.01f)
                {
                    float opCenterZ = opStart + (opWidth * 0.5f);

                    if (op.BottomOffset > 0.01f)
                    {
                        CreateBox($"Sill_{i}", wallRoot.transform, new Vector3(0.0f, op.BottomOffset * 0.5f, opCenterZ), new Vector3(WallThickness, op.BottomOffset, opWidth), material);
                    }

                    float topStart = op.BottomOffset + op.Height;
                    float lintelHeight = height - topStart;
                    if (lintelHeight > 0.01f)
                    {
                        CreateBox($"Lintel_{i}", wallRoot.transform, new Vector3(0.0f, topStart + (lintelHeight * 0.5f), opCenterZ), new Vector3(WallThickness, lintelHeight, opWidth), material);
                    }
                }

                cursor = Mathf.Max(cursor, opEnd);
            }

            if (length - cursor > 0.01f)
            {
                float segLen = length - cursor;
                CreateBox($"Segment_{segIndex}", wallRoot.transform, new Vector3(0.0f, height * 0.5f, cursor + (segLen * 0.5f)), new Vector3(WallThickness, height, segLen), material);
            }
        }

        private static Door PlaceDoor(
            string name,
            Transform parent,
            Vector3 openingCenter,
            float yawDegrees,
            Material material,
            bool startOpen,
            float openAngle)
        {
            GameObject doorRoot = new GameObject(name);
            doorRoot.transform.SetParent(parent, false);
            doorRoot.transform.SetPositionAndRotation(openingCenter, Quaternion.Euler(0.0f, yawDegrees, 0.0f));

            GameObject hinge = new GameObject("Door_Hinge");
            hinge.transform.SetParent(doorRoot.transform, false);
            hinge.transform.localPosition = new Vector3(-DoorWidth * 0.5f, 0.0f, 0.0f);
            hinge.transform.localRotation = Quaternion.identity;

            Door door = hinge.AddComponent<Door>();
            SerializedObject so = new SerializedObject(door);
            so.FindProperty("openAngle").floatValue = openAngle;
            so.FindProperty("startOpen").boolValue = startOpen;
            so.ApplyModifiedPropertiesWithoutUndo();

            CreateBox("DoorPanel", hinge.transform, new Vector3(DoorWidth * 0.5f, DoorHeight * 0.5f, 0.0f), new Vector3(DoorWidth, DoorHeight, 0.08f), material);

            return door;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localRotation = Quaternion.identity;
            box.transform.localScale = localScale;
            if (material != null)
            {
                box.GetComponent<Renderer>().sharedMaterial = material;
            }
            return box;
        }

        private static ItemData GetOrCreateHouseKeyAsset()
        {
            ItemData existing = AssetDatabase.LoadAssetAtPath<ItemData>(HouseKeyAssetPath);
            if (existing != null)
            {
                return existing;
            }

            ItemData key = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject so = new SerializedObject(key);
            so.FindProperty("id").stringValue = "house_key";
            so.FindProperty("displayName").stringValue = "Key";
            so.FindProperty("description").stringValue = "[PLACEHOLDER] House key description.";
            so.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(key, HouseKeyAssetPath);
            return key;
        }

        private static MaterialPalette LoadOrCreateMaterials()
        {
            return new MaterialPalette
            {
                Wall = LoadOrCreateMaterial("Mat_House_Wall", new Color(0.24f, 0.25f, 0.27f), 0.1f),
                Floor = LoadOrCreateMaterial("Mat_House_Floor", new Color(0.18f, 0.13f, 0.10f), 0.22f),
                Trim = LoadOrCreateMaterial("Mat_House_Trim", new Color(0.12f, 0.09f, 0.08f), 0.2f),
                Ground = LoadOrCreateMaterial("Mat_House_Ground", new Color(0.08f, 0.09f, 0.11f), 0.3f),
                Paper = LoadOrCreateMaterial("Mat_House_Paper", new Color(0.81f, 0.77f, 0.69f), 0.05f),
                Brass = LoadOrCreateMaterial("Mat_House_Brass", new Color(0.75f, 0.58f, 0.22f), 0.65f),
                PhotoA = LoadOrCreateMaterial("Mat_House_PhotoA", new Color(0.45f, 0.52f, 0.58f), 0.1f),
                PhotoB = LoadOrCreateMaterial("Mat_House_PhotoB", new Color(0.56f, 0.44f, 0.38f), 0.1f),
                PhotoC = LoadOrCreateMaterial("Mat_House_PhotoC", new Color(0.42f, 0.50f, 0.43f), 0.1f),
                PhotoAlt = LoadOrCreateMaterial("Mat_House_PhotoAlt", new Color(0.55f, 0.14f, 0.14f), 0.1f)
            };
        }

        private static Material LoadOrCreateMaterial(string matName, Color color, float smoothness)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader) { name = matName };
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string normalized = folderPath.Replace('\\', '/');
            string[] parts = normalized.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
