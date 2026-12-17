#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using DeadlineRush.Core;
using DeadlineRush.Systems;
using DeadlineRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeadlineRush.World.Editor
{
    /// <summary>
    /// Công cụ Editor cho Agent C (Đặng Tuấn Nam):
    /// Tự động dựng toàn bộ Prefabs World (PRE_*.prefab) và Scene Game.unity (6 khu vực + UI + Atmosphere).
    /// </summary>
    public static class WorldSceneBuilder
    {
        private const string PrefabsRoot = "Assets/_Project/Prefabs/World";
        private const string DefinitionsRoot = "Assets/_Project/Prefabs/World/Definitions";
        private const string ScenesRoot = "Assets/_Project/Scenes";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string ArtRoot = "Assets/_Project/Art/Placeholders";
        private const string AtmosphereRigPath = "Assets/_Project/Art/Prefabs/AtmosphereRig.prefab";

        [MenuItem("Deadline Rush/Agent C/Build World Prefabs & Game Scene")]
        private static void BuildAllFromMenu()
        {
            if (!ConfirmOverwriteExistingScenes()) return;
            BuildAll();
        }

        public static bool ConfirmOverwriteExistingScenes()
        {
            if (Application.isBatchMode) return true;

            bool hasExistingScene = File.Exists(MainMenuScenePath) || File.Exists(GameScenePath);
            if (!hasExistingScene) return true;

            return EditorUtility.DisplayDialog(
                "Dựng lại scene?",
                "Thao tác này sẽ GHI ĐÈ MainMenu.unity và Game.unity bằng UI mặc định.\n" +
                "Mọi giao diện pixel-art đã ghép (Main Menu, Memory, Dialogue, Computer, Phone...) sẽ bị mất.\n\n" +
                "Bạn có chắc chắn muốn ghi đè không?",
                "Ghi đè",
                "Hủy");
        }

        public static void BuildAll()
        {
            EnsureFolder("Assets/_Project/Prefabs");
            EnsureFolder(PrefabsRoot);
            EnsureFolder(DefinitionsRoot);
            EnsureFolder(ScenesRoot);

            var actions = CreateOrUpdateActionAssets();
            var prefabs = CreateOrUpdateWorldPrefabs(actions);
            BuildGameScene(actions, prefabs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Agent C] Built World Prefabs (PRE_*) and Assets/_Project/Scenes/Game.unity successfully.");
        }

        public static void BuildFromCLI()
        {
            try
            {
                BuildAll();
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WorldSceneBuilder] Failed: {ex}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        // ─── 1. ActionDefinition Assets (Validated by GameDataValidationTests) ──

        private static Dictionary<string, ActionDefinition> CreateOrUpdateActionAssets()
        {
            var dict = new Dictionary<string, ActionDefinition>();
            dict["act_code"] = UpsertActionAsset("ACT_Code", "act_code", "Code đồ án", 20, -15, 3, 15, AreaId.Dorm, true);
            dict["act_research"] = UpsertActionAsset("ACT_Research", "act_research", "Tìm tài liệu", 15, -5, 2, 5, AreaId.Library, true);
            dict["act_eat"] = UpsertActionAsset("ACT_Eat", "act_eat", "Ăn uống", 15, 20, -5, 0, AreaId.Canteen, true);
            dict["act_rest"] = UpsertActionAsset("ACT_Rest", "act_rest", "Nghỉ ngơi", 30, 30, -10, 0, AreaId.Dorm, true);
            dict["act_explore"] = UpsertActionAsset("ACT_Explore", "act_explore", "Khám phá", 15, -5, 2, 0, AreaId.Dorm, false);
            dict["act_explore_lab"] = UpsertActionAsset("ACT_ExploreLab", "act_explore_lab", "Kiểm tra máy phòng Lab", 15, -8, 3, 0, AreaId.Lab, true);
            dict["act_dialogue"] = UpsertActionAsset("ACT_Dialogue", "act_dialogue", "Trò chuyện", 5, 0, -2, 0, AreaId.Canteen, false);
            return dict;
        }

        private static ActionDefinition UpsertActionAsset(
            string fileName,
            string actionId,
            string displayName,
            int minutes,
            int dEnergy,
            int dStress,
            int dProgress,
            AreaId requiredArea,
            bool requiresArea)
        {
            string path = $"{DefinitionsRoot}/{fileName}.asset";
            ActionDefinition asset = AssetDatabase.LoadAssetAtPath<ActionDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ActionDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.actionId = actionId;
            asset.displayName = displayName;
            asset.minutes = minutes;
            asset.dEnergy = dEnergy;
            asset.dStress = dStress;
            asset.dProgress = dProgress;
            asset.requiredArea = requiredArea;
            asset.requiresArea = requiresArea;
            if (asset.conditions == null)
            {
                asset.conditions = Array.Empty<Condition>();
            }

            EditorUtility.SetDirty(asset);
            return asset;
        }

        // ─── 2. World Prefabs (PRE_*) ────────────────────────────────────────────

        private class WorldPrefabs
        {
            public GameObject Player;
            public GameObject Npc;
            public GameObject AreaTransition;
            public GameObject DoorLock;
            public GameObject DormComputer;
            public GameObject Bed;
            public GameObject Phone;
            public GameObject Bookshelf;
            public GameObject CanteenCounter;
            public GameObject LabComputer;
            public GameObject LoopRecord;
            public GameObject ClueSpot;
            public GameObject WorldManager;
            public GameObject UIListItem;
        }

        private static WorldPrefabs CreateOrUpdateWorldPrefabs(Dictionary<string, ActionDefinition> actions)
        {
            Sprite iconE = LoadSprite($"{ArtRoot}/UI/icon_interact_e.png");
            Sprite pDown = LoadSprite($"{ArtRoot}/Characters/player_idle_down.png");
            Sprite pLeft = LoadSprite($"{ArtRoot}/Characters/player_idle_left.png");
            Sprite pRight = LoadSprite($"{ArtRoot}/Characters/player_idle_right.png");
            Sprite pUp = LoadSprite($"{ArtRoot}/Characters/player_idle_up.png");
            Sprite npcDown = LoadSprite($"{ArtRoot}/Characters/npc_idle_down.png");

            Sprite sprComputer = LoadSprite($"{ArtRoot}/Props/prop_computer.png");
            Sprite sprBed = LoadSprite($"{ArtRoot}/Props/prop_bed.png");
            Sprite sprPhone = LoadSprite($"{ArtRoot}/Props/prop_phone.png");
            Sprite sprDoor = LoadSprite($"{ArtRoot}/Props/prop_door.png");
            Sprite sprBookshelf = LoadSprite($"{ArtRoot}/Props/prop_bookshelf.png");
            Sprite sprCounter = LoadSprite($"{ArtRoot}/Props/prop_counter.png");
            Sprite sprLoopRecord = LoadSprite($"{ArtRoot}/Props/prop_loop_record.png");
            Sprite sprTileCarpet = LoadSprite($"{ArtRoot}/Tiles/tile_carpet.png");

            var prefabs = new WorldPrefabs();

            // Player
            prefabs.Player = BuildAndSavePrefab("PRE_Player", go =>
            {
                go.tag = "Player";
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = pDown;
                sr.sortingOrder = 10;

                var rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.75f, 0.5f);
                col.offset = new Vector2(0f, 0.25f);

                var pc = go.AddComponent<PlayerController>();
                pc.SetDirectionalSprites(pDown, pLeft, pRight, pUp);
            });

            // NPC
            prefabs.Npc = BuildAndSavePrefab("PRE_NPC", go =>
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.8f, 1.8f);

                var visual = new GameObject("Visual");
                visual.transform.SetParent(go.transform, false);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = npcDown;
                sr.sortingOrder = 9;

                var npc = go.AddComponent<NPCController>();
                AssignPromptIcon(go, npc, iconE, 1.7f);
            });

            // AreaTransition
            prefabs.AreaTransition = BuildAndSavePrefab("PRE_AreaTransition", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprTileCarpet;
                sr.color = new Color(0.95f, 0.85f, 0.45f, 0.55f);
                sr.sortingOrder = 2;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.2f, 1.2f);

                var tr = go.AddComponent<AreaTransition>();
                AssignPromptIcon(go, tr, iconE, 1.0f);
            });

            // DoorLock
            prefabs.DoorLock = BuildAndSavePrefab("PRE_DoorLock", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprDoor;
                sr.sortingOrder = 5;

                var trigger = go.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(1.8f, 1.8f);

                var blocker = new GameObject("SolidBlocker");
                blocker.transform.SetParent(go.transform, false);
                var solidCol = blocker.AddComponent<BoxCollider2D>();
                solidCol.isTrigger = false;
                solidCol.size = new Vector2(1.0f, 1.0f);

                var doorLock = go.AddComponent<DoorLock>();
                doorLock.Configure(null, solidCol);
                AssignPromptIcon(go, doorLock, iconE, 1.3f);
            });

            // Dorm Computer
            prefabs.DormComputer = BuildAndSavePrefab("PRE_DormComputer", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprComputer;
                sr.sortingOrder = 5;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.8f, 1.8f);

                var comp = go.AddComponent<ComputerInteractable>();
                AssignPromptIcon(go, comp, iconE, 1.3f);
            });

            // Bed
            prefabs.Bed = BuildAndSavePrefab("PRE_Bed", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprBed;
                sr.sortingOrder = 5;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(2.0f, 1.8f);

                var act = go.AddComponent<ActionInteractable>();
                act.Configure("act_rest", actions["act_rest"]);
                SetPrivateField(act, "promptText", "E — Nghỉ ngơi trên giường");
                AssignPromptIcon(go, act, iconE, 1.3f);
            });

            // Phone
            prefabs.Phone = BuildAndSavePrefab("PRE_Phone", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprPhone;
                sr.sortingOrder = 6;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.6f, 1.6f);

                var phone = go.AddComponent<PhoneInteractable>();
                AssignPromptIcon(go, phone, iconE, 1.1f);
            });

            // Bookshelf
            prefabs.Bookshelf = BuildAndSavePrefab("PRE_Bookshelf", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprBookshelf;
                sr.sortingOrder = 5;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(2.0f, 1.8f);

                var shelf = go.AddComponent<LibraryBookshelfInteractable>();
                shelf.Configure(actions["act_research"]);
                AssignPromptIcon(go, shelf, iconE, 1.4f);
            });

            // Canteen Counter
            prefabs.CanteenCounter = BuildAndSavePrefab("PRE_CanteenCounter", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprCounter;
                sr.sortingOrder = 5;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(2.2f, 1.8f);

                var counter = go.AddComponent<CanteenCounterInteractable>();
                counter.Configure(actions["act_eat"]);
                AssignPromptIcon(go, counter, iconE, 1.3f);
            });

            // Lab Computer
            prefabs.LabComputer = BuildAndSavePrefab("PRE_LabComputer", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprComputer;
                sr.sortingOrder = 5;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.8f, 1.8f);

                var labComp = go.AddComponent<LabComputerInteractable>();
                labComp.Configure(actions["act_explore_lab"]);
                AssignPromptIcon(go, labComp, iconE, 1.3f);
            });

            // Loop Record
            prefabs.LoopRecord = BuildAndSavePrefab("PRE_LoopRecord", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprLoopRecord;
                sr.sortingOrder = 5;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.8f, 1.8f);

                var loopRec = go.AddComponent<LoopRecordInteractable>();
                AssignPromptIcon(go, loopRec, iconE, 1.3f);
            });

            // Clue Spot
            prefabs.ClueSpot = BuildAndSavePrefab("PRE_ClueSpot", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprTileCarpet;
                sr.color = new Color(0.8f, 0.9f, 1f, 0.8f);
                sr.sortingOrder = 4;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.6f, 1.6f);

                var spot = go.AddComponent<ClueSpotInteractable>();
                AssignPromptIcon(go, spot, iconE, 1.0f);
            });

            // World Manager
            prefabs.WorldManager = BuildAndSavePrefab("PRE_WorldManager", go =>
            {
                go.AddComponent<AreaManager>();
                go.AddComponent<WorldAnomalyController>();
                go.AddComponent<WorldBootstrap>();
                go.AddComponent<EventDirector>();
                go.AddComponent<ActionSystem>();
            });

            // Reusable active UI list item prefab (used by ComputerUI/DialogueRunner/PhoneUI/JournalUI/MemoryUI)
            prefabs.UIListItem = BuildAndSavePrefab("PRE_WorldUIItem", go =>
            {
                var rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(260, 32);
                var img = go.AddComponent<Image>();
                img.color = new Color(0.18f, 0.22f, 0.30f, 0.9f);
                go.AddComponent<Button>();

                var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(go.transform, false);
                var txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(8, 2);
                txtRt.offsetMax = new Vector2(-8, -2);
                var tmp = txtGo.GetComponent<TextMeshProUGUI>();
                tmp.fontSize = 14;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
            });

            return prefabs;
        }

        private static GameObject BuildAndSavePrefab(string prefabName, Action<GameObject> setup)
        {
            GameObject temp = new GameObject(prefabName);
            setup(temp);

            string path = $"{PrefabsRoot}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
            UnityEngine.Object.DestroyImmediate(temp);
            return saved;
        }

        // ─── 3. Game Scene (6 Areas + World Objects + Atmosphere + UI) ─────────

        private static void BuildGameScene(Dictionary<string, ActionDefinition> actions, WorldPrefabs prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.09f, 1f);
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();
            var urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            var camFollow = camObj.AddComponent<CameraFollow2D>();

            // AtmosphereRig (Agent D)
            GameObject atmosPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AtmosphereRigPath);
            if (atmosPrefab != null)
            {
                PrefabUtility.InstantiatePrefab(atmosPrefab);
            }

            // WorldManager
            GameObject wmObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.WorldManager);
            wmObj.name = "WorldManager";
            AreaManager areaManager = wmObj.GetComponent<AreaManager>();
            WorldAnomalyController anomalyController = wmObj.GetComponent<WorldAnomalyController>();

            // GameManager
            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();

            // Player
            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Player);
            playerObj.name = "Player";
            playerObj.transform.position = new Vector3(0f, -1.5f, 0f);
            camFollow.SetTarget(playerObj.transform);

            // ─── Build 6 Areas ────────────────────────────────────────────
            Transform worldRoot = new GameObject("World_6Areas").transform;

            var dorm = CreateAreaRoom(worldRoot, "Area_Dorm", new Vector2(0f, 0f), 12, 8, "tile_floor_dorm");
            var hallway = CreateAreaRoom(worldRoot, "Area_Hallway", new Vector2(24f, 0f), 16, 6, "tile_floor_hallway");
            var library = CreateAreaRoom(worldRoot, "Area_Library", new Vector2(24f, 16f), 12, 8, "tile_floor_library");
            var lab = CreateAreaRoom(worldRoot, "Area_Lab", new Vector2(24f, -16f), 12, 8, "tile_floor_lab");
            var canteen = CreateAreaRoom(worldRoot, "Area_Canteen", new Vector2(-22f, 0f), 12, 8, "tile_floor_canteen");
            var secret = CreateAreaRoom(worldRoot, "Area_SecretArea", new Vector2(48f, 0f), 10, 8, "tile_floor_secret");

            // Spawns
            Transform dormSpawn = CreateMarker(dorm, "Spawn_Dorm", new Vector3(0f, -1.5f, 0f));
            Transform dormFromHallway = CreateMarker(dorm, "Spawn_DormFromHallway", new Vector3(4.2f, 0f, 0f));
            Transform dormFromCanteen = CreateMarker(dorm, "Spawn_DormFromCanteen", new Vector3(-4.2f, 0f, 0f));

            Transform hallwayFromDorm = CreateMarker(hallway, "Spawn_HallwayFromDorm", new Vector3(-6.2f, 0f, 0f));
            Transform hallwayFromLibrary = CreateMarker(hallway, "Spawn_HallwayFromLibrary", new Vector3(0f, 1.5f, 0f));
            Transform hallwayFromLab = CreateMarker(hallway, "Spawn_HallwayFromLab", new Vector3(0f, -1.5f, 0f));
            Transform hallwayFromSecret = CreateMarker(hallway, "Spawn_HallwayFromSecret", new Vector3(5.8f, 0f, 0f));

            Transform librarySpawn = CreateMarker(library, "Spawn_Library", new Vector3(0f, -2.2f, 0f));
            Transform labSpawn = CreateMarker(lab, "Spawn_Lab", new Vector3(0f, 2.2f, 0f));
            Transform canteenSpawn = CreateMarker(canteen, "Spawn_Canteen", new Vector3(4.2f, 0f, 0f));
            Transform secretSpawn = CreateMarker(secret, "Spawn_SecretArea", new Vector3(-3.2f, 0f, 0f));

            // Transitions (0 phút)
            PlaceTransition(prefabs.AreaTransition, dorm, "Door_DormToHallway", new Vector3(5.2f, 0f, 0f), AreaId.Hallway, hallwayFromDorm);
            PlaceTransition(prefabs.AreaTransition, hallway, "Door_HallwayToDorm", new Vector3(-7.2f, 0f, 0f), AreaId.Dorm, dormFromHallway);

            PlaceTransition(prefabs.AreaTransition, dorm, "Door_DormToCanteen", new Vector3(-5.2f, 0f, 0f), AreaId.Canteen, canteenSpawn);
            PlaceTransition(prefabs.AreaTransition, canteen, "Door_CanteenToDorm", new Vector3(5.2f, 0f, 0f), AreaId.Dorm, dormFromCanteen);

            PlaceTransition(prefabs.AreaTransition, hallway, "Door_HallwayToLibrary", new Vector3(0f, 2.4f, 0f), AreaId.Library, librarySpawn);
            PlaceTransition(prefabs.AreaTransition, library, "Door_LibraryToHallway", new Vector3(0f, -3.2f, 0f), AreaId.Hallway, hallwayFromLibrary);

            PlaceTransition(prefabs.AreaTransition, hallway, "Door_HallwayToLab", new Vector3(0f, -2.4f, 0f), AreaId.Lab, labSpawn);
            PlaceTransition(prefabs.AreaTransition, lab, "Door_LabToHallway", new Vector3(0f, 3.2f, 0f), AreaId.Hallway, hallwayFromLab);

            PlaceTransition(prefabs.AreaTransition, secret, "Door_SecretToHallway", new Vector3(-4.2f, 0f, 0f), AreaId.Hallway, hallwayFromSecret);

            // DoorLock (2728) at far end of Hallway -> SecretArea
            GameObject doorLockObj = InstantiateUnder(prefabs.DoorLock, hallway, "DoorLock_SecretArea", new Vector3(7.2f, 0f, 0f));
            DoorLock doorLock = doorLockObj.GetComponent<DoorLock>();
            Collider2D solidBlocker = doorLockObj.transform.Find("SolidBlocker")?.GetComponent<Collider2D>();
            doorLock.Configure(secretSpawn, solidBlocker);

            // ─── Area Interactables ───────────────────────────────────────
            // Dorm: Computer, Bed, Phone, Strange Note, E01 Anomaly Prop + Inspect
            GameObject dormCompObj = InstantiateUnder(prefabs.DormComputer, dorm, "DormComputer", new Vector3(-2.5f, 2.3f, 0f));
            SpriteRenderer dormGlow = CreateGlowChild(dormCompObj.transform, "DormComputerGlow");

            InstantiateUnder(prefabs.Bed, dorm, "DormBed", new Vector3(3.2f, 2.2f, 0f));
            GameObject phoneObj = InstantiateUnder(prefabs.Phone, dorm, "DormPhone", new Vector3(-0.5f, 2.3f, 0f));
            GameObject phoneAlert = CreateMarkerSprite(phoneObj.transform, "PhoneAlert", new Vector3(0.25f, 0.35f, 0f), Color.red);

            GameObject noteObj = InstantiateUnder(prefabs.ClueSpot, dorm, "DormNoteSpot", new Vector3(-3.5f, -2.0f, 0f));
            var noteSpot = noteObj.GetComponent<ClueSpotInteractable>();
            noteSpot.Configure(ClueSystem.ClueMinor01, AreaId.Dorm, true, 0, null);
            SetPrivateField(noteSpot, "promptText", "E — Kiểm tra mẩu giấy dưới bàn");

            // E01 Anomaly prop + inspect spot
            GameObject anomalyProp = new GameObject("DormAnomalyNotebook");
            anomalyProp.transform.SetParent(dorm, false);
            anomalyProp.transform.localPosition = new Vector3(1.2f, 1.8f, 0f);
            var anomalySr = anomalyProp.AddComponent<SpriteRenderer>();
            anomalySr.sprite = LoadSprite($"{ArtRoot}/Tiles/tile_carpet.png");
            anomalySr.color = new Color(0.95f, 0.9f, 0.7f, 1f);
            anomalySr.sortingOrder = 6;
            anomalyProp.transform.localScale = new Vector3(0.55f, 0.45f, 1f);

            GameObject e01Inspect = InstantiateUnder(prefabs.ClueSpot, dorm, "E01_AnomalyInspect", new Vector3(2.3f, 2.25f, 0f));
            var e01Spot = e01Inspect.GetComponent<ClueSpotInteractable>();
            e01Spot.Configure(ClueSystem.ClueMinor01, AreaId.Dorm, false, 7, "anomaly_e01");
            SetPrivateField(e01Spot, "promptText", "E — Kiểm tra vật thể bị dịch chuyển");
            e01Inspect.SetActive(false);

            // Hallway: Scratched Wall clue + E05 Shadow Figure
            GameObject scratchObj = InstantiateUnder(prefabs.ClueSpot, hallway, "HallwayScratchedWall", new Vector3(5.6f, 2.0f, 0f));
            var scratchSpot = scratchObj.GetComponent<ClueSpotInteractable>();
            scratchSpot.Configure(ClueSystem.ClueMinor05, AreaId.Hallway, true, 0, null);
            SetPrivateField(scratchSpot, "promptText", "E — Xem vết cào trên tường");

            GameObject shadowObj = new GameObject("E05_HallwayShadow");
            shadowObj.transform.SetParent(hallway, false);
            shadowObj.transform.localPosition = new Vector3(4.5f, 0f, 0f);
            var shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = LoadSprite($"{ArtRoot}/Characters/npc_idle_down.png");
            shadowSr.color = new Color(0.08f, 0.08f, 0.12f, 0.85f);
            shadowSr.sortingOrder = 11;
            shadowObj.SetActive(false);

            // Library: Bookshelf + sparkle
            GameObject shelfObj = InstantiateUnder(prefabs.Bookshelf, library, "LibraryBookshelf", new Vector3(0f, 2.2f, 0f));
            GameObject librarySparkle = CreateMarkerSprite(shelfObj.transform, "PasscodeSparkle", new Vector3(0f, 0.5f, 0f), Color.cyan);

            // Lab: Lab Computer
            GameObject labCompObj = InstantiateUnder(prefabs.LabComputer, lab, "LabComputer", new Vector3(0f, -2.2f, 0f));
            SpriteRenderer labGlow = CreateGlowChild(labCompObj.transform, "LabComputerGlow");

            // Canteen: Counter + NPC + Old Photo
            InstantiateUnder(prefabs.CanteenCounter, canteen, "CanteenCounter", new Vector3(-3.0f, 2.0f, 0f));
            InstantiateUnder(prefabs.Npc, canteen, "NPC_Roommate", new Vector3(-0.5f, 1.0f, 0f));
            GameObject photoObj = InstantiateUnder(prefabs.ClueSpot, canteen, "CanteenOldPhoto", new Vector3(-3.5f, -2.0f, 0f));
            var photoSpot = photoObj.GetComponent<ClueSpotInteractable>();
            photoSpot.Configure(ClueSystem.ClueMinor02, AreaId.Canteen, true, 0, null);
            SetPrivateField(photoSpot, "promptText", "E — Nhặt tấm ảnh cũ trên bàn");

            // SecretArea: Loop Record
            InstantiateUnder(prefabs.LoopRecord, secret, "SecretLoopRecord", new Vector3(2.0f, 0f, 0f));

            // Wire AreaManager zones
            var zones = new List<AreaManager.AreaZone>
            {
                new AreaManager.AreaZone { areaId = AreaId.Dorm, displayName = "Phòng KTX", spawnPoint = dormSpawn, cameraBounds = new Bounds(new Vector3(0f, 0f, 0f), new Vector3(14f, 10f, 10f)) },
                new AreaManager.AreaZone { areaId = AreaId.Hallway, displayName = "Hành lang", spawnPoint = hallwayFromDorm, cameraBounds = new Bounds(new Vector3(24f, 0f, 0f), new Vector3(18f, 8f, 10f)) },
                new AreaManager.AreaZone { areaId = AreaId.Library, displayName = "Thư viện", spawnPoint = librarySpawn, cameraBounds = new Bounds(new Vector3(24f, 16f, 0f), new Vector3(14f, 10f, 10f)) },
                new AreaManager.AreaZone { areaId = AreaId.Lab, displayName = "Phòng Lab", spawnPoint = labSpawn, cameraBounds = new Bounds(new Vector3(24f, -16f, 0f), new Vector3(14f, 10f, 10f)) },
                new AreaManager.AreaZone { areaId = AreaId.Canteen, displayName = "Căn tin", spawnPoint = canteenSpawn, cameraBounds = new Bounds(new Vector3(-22f, 0f, 0f), new Vector3(14f, 10f, 10f)) },
                new AreaManager.AreaZone { areaId = AreaId.SecretArea, displayName = "Khu vực bí mật", spawnPoint = secretSpawn, cameraBounds = new Bounds(new Vector3(48f, 0f, 0f), new Vector3(12f, 10f, 10f)) },
            };
            areaManager.SetAreaZones(zones);

            // Wire WorldAnomalyController references
            anomalyController.ConfigureReferences(
                anomalyProp.transform,
                e01Inspect,
                phoneAlert,
                doorLockObj.transform,
                shadowObj,
                dormGlow,
                labGlow,
                librarySparkle);

            // Wire EventSystem (New Input System) & Minimal Gameplay UI Canvas
            CreateGameplayUI(actions["act_code"], prefabs.UIListItem);

            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        // ─── Room & Prop Helpers ─────────────────────────────────────────────────

        private static Transform CreateAreaRoom(Transform parent, string name, Vector2 center, int width, int height, string floorTileName)
        {
            GameObject room = new GameObject(name);
            room.transform.SetParent(parent, false);
            room.transform.position = new Vector3(center.x, center.y, 0f);

            Sprite floorSpr = LoadSprite($"{ArtRoot}/Tiles/{floorTileName}.png");
            Sprite wallSpr = LoadSprite($"{ArtRoot}/Tiles/tile_wall.png");

            GameObject floor = new GameObject("Floor");
            floor.transform.SetParent(room.transform, false);
            var floorSr = floor.AddComponent<SpriteRenderer>();
            floorSr.sprite = floorSpr;
            floorSr.drawMode = SpriteDrawMode.Tiled;
            floorSr.size = new Vector2(width, height);
            floorSr.sortingOrder = 0;

            // 4 boundary walls with solid BoxCollider2D
            CreateWall(room.transform, "Wall_Top", new Vector2(0f, height * 0.5f + 0.5f), new Vector2(width + 2f, 1f), wallSpr);
            CreateWall(room.transform, "Wall_Bottom", new Vector2(0f, -height * 0.5f - 0.5f), new Vector2(width + 2f, 1f), wallSpr);
            CreateWall(room.transform, "Wall_Left", new Vector2(-width * 0.5f - 0.5f, 0f), new Vector2(1f, height), wallSpr);
            CreateWall(room.transform, "Wall_Right", new Vector2(width * 0.5f + 0.5f, 0f), new Vector2(1f, height), wallSpr);

            return room.transform;
        }

        private static void CreateWall(Transform parent, string name, Vector2 localPos, Vector2 size, Sprite wallSpr)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = localPos;

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = wallSpr;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 1;

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static Transform CreateMarker(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject CreateMarkerSprite(Transform parent, string name, Vector3 localPos, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite($"{ArtRoot}/UI/icon_interact_e.png");
            sr.color = color;
            sr.sortingOrder = 12;
            go.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
            go.SetActive(false);
            return go;
        }

        private static SpriteRenderer CreateGlowChild(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite($"{ArtRoot}/Tiles/tile_carpet.png");
            sr.sortingOrder = 6;
            sr.enabled = false;
            return sr;
        }

        private static GameObject InstantiateUnder(GameObject prefab, Transform parent, string name, Vector3 localPos)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        private static void PlaceTransition(
            GameObject prefab,
            Transform parent,
            string name,
            Vector3 localPos,
            AreaId targetArea,
            Transform destSpawn)
        {
            GameObject go = InstantiateUnder(prefab, parent, name, localPos);
            AreaTransition tr = go.GetComponent<AreaTransition>();
            tr.Configure(targetArea, destSpawn, true);
        }

        private static void AssignPromptIcon(GameObject root, Interactable interactable, Sprite iconSprite, float heightOffset)
        {
            GameObject iconObj = new GameObject("PromptIcon_E");
            iconObj.transform.SetParent(root.transform, false);
            iconObj.transform.localPosition = new Vector3(0f, heightOffset, 0f);
            var sr = iconObj.AddComponent<SpriteRenderer>();
            sr.sprite = iconSprite;
            sr.sortingOrder = 20;
            iconObj.SetActive(false);

            SetPrivateField(interactable, "worldPromptIcon", iconObj);
            SetPrivateField(interactable, "promptHeightOffset", heightOffset);
        }

        // ─── Minimal Wired UI Canvas (Agent B Controllers) ───────────────────────

        private static void CreateGameplayUI(ActionDefinition codeActionDef, GameObject uiListItemPrefab)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObj = new GameObject("GameplayUI_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            canvasObj.AddComponent<GraphicRaycaster>();

            // HUD
            var hudPanel = CreateUIPanel(canvasObj.transform, "HUD_Panel", new Vector2(0, 1), new Vector2(0, 1), new Vector2(15, -15), new Vector2(360, 150), new Color(0, 0, 0, 0.55f));
            var hud = canvasObj.AddComponent<HUDController>();
            var clockTxt = CreateUIText(hudPanel.transform, "ClockText", "18:00", new Vector2(10, -10), new Vector2(140, 32), 24);
            var progTxt = CreateUIText(hudPanel.transform, "ProgressText", "Tiến độ: 0%", new Vector2(10, -48), new Vector2(340, 24), 16);
            var engTxt = CreateUIText(hudPanel.transform, "EnergyText", "Energy: 100/100", new Vector2(10, -76), new Vector2(340, 24), 16);
            var strTxt = CreateUIText(hudPanel.transform, "StressText", "Stress: 10/100", new Vector2(10, -104), new Vector2(340, 24), 16);
            var promptObj = CreateUIPanel(canvasObj.transform, "InteractionPrompt", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(360, 44), new Color(0, 0, 0, 0.75f));
            var promptTxt = CreateUIText(promptObj.transform, "PromptText", "E — Tương tác", new Vector2(10, -8), new Vector2(340, 28), 18);
            var toastObj = CreateUIPanel(canvasObj.transform, "ToastPanel", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(560, 50), new Color(0.1f, 0.1f, 0.15f, 0.85f));
            var toastTxt = CreateUIText(toastObj.transform, "ToastText", "", new Vector2(15, -10), new Vector2(530, 30), 16);

            SetPrivateField(hud, "clockText", clockTxt);
            SetPrivateField(hud, "progressText", progTxt);
            SetPrivateField(hud, "energyText", engTxt);
            SetPrivateField(hud, "stressText", strTxt);
            SetPrivateField(hud, "interactionPromptObj", promptObj);
            SetPrivateField(hud, "interactionPromptText", promptTxt);
            SetPrivateField(hud, "toastPanelObj", toastObj);
            SetPrivateField(hud, "toastText", toastTxt);

            // Action Confirm Modal
            var confirmModal = canvasObj.AddComponent<ActionConfirmModal>();
            var confirmPanel = CreateCenteredPanel(canvasObj.transform, "ActionConfirmPanel", new Vector2(440, 280));
            var titleTxt = CreateUIText(confirmPanel.transform, "Title", "XÁC NHẬN", new Vector2(20, -20), new Vector2(400, 32), 20);
            var timeTxt = CreateUIText(confirmPanel.transform, "TimeCost", "", new Vector2(20, -65), new Vector2(400, 26), 16);
            var costEngTxt = CreateUIText(confirmPanel.transform, "EnergyCost", "", new Vector2(20, -95), new Vector2(400, 26), 16);
            var costStrTxt = CreateUIText(confirmPanel.transform, "StressCost", "", new Vector2(20, -125), new Vector2(400, 26), 16);
            var costProgTxt = CreateUIText(confirmPanel.transform, "ProgressCost", "", new Vector2(20, -155), new Vector2(400, 26), 16);
            var btnConfirm = CreateUIButton(confirmPanel.transform, "BtnConfirm", "Xác nhận", new Vector2(40, -210), new Vector2(160, 42));
            var btnCancel = CreateUIButton(confirmPanel.transform, "BtnCancel", "Hủy", new Vector2(240, -210), new Vector2(160, 42));
            confirmPanel.SetActive(false);

            SetPrivateField(confirmModal, "modalPanel", confirmPanel);
            SetPrivateField(confirmModal, "actionTitleText", titleTxt);
            SetPrivateField(confirmModal, "costTimeText", timeTxt);
            SetPrivateField(confirmModal, "costEnergyText", costEngTxt);
            SetPrivateField(confirmModal, "costStressText", costStrTxt);
            SetPrivateField(confirmModal, "costProgressText", costProgTxt);
            SetPrivateField(confirmModal, "confirmButton", btnConfirm);
            SetPrivateField(confirmModal, "cancelButton", btnCancel);

            // ComputerUI (wired with ACT_Code!)
            var compUi = canvasObj.AddComponent<ComputerUI>();
            var compPanel = CreateCenteredPanel(canvasObj.transform, "ComputerPanel", new Vector2(720, 480));
            var compNormal = new GameObject("NormalTab", typeof(RectTransform));
            compNormal.transform.SetParent(compPanel.transform, false);
            var compFinal = new GameObject("FinalChoicePanel", typeof(RectTransform));
            compFinal.transform.SetParent(compPanel.transform, false);
            compFinal.SetActive(false);

            var compProgTxt = CreateUIText(compNormal.transform, "CompProgress", "TIẾN ĐỘ ĐỒ ÁN: 0%", new Vector2(20, -20), new Vector2(400, 32), 20);
            var compBanner = CreateUIPanel(compNormal.transform, "SubmissionBanner", new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -56), new Vector2(680, 28), new Color(0.6f, 0.1f, 0.1f, 0.85f));
            CreateUIText(compBanner.transform, "BannerTxt", "PROJECT COMPLETED — SUBMISSION SUCCESSFUL — ATTEMPT #28", new Vector2(10, -3), new Vector2(660, 22), 14);
            compBanner.SetActive(false);

            var btnCode = CreateUIButton(compNormal.transform, "BtnCode", "Code đồ án (+15%)", new Vector2(20, -92), new Vector2(220, 40));
            var btnCloseComp = CreateUIButton(compPanel.transform, "BtnCloseComp", "Đóng", new Vector2(580, -20), new Vector2(110, 36));
            var attContainer = CreateVerticalListContainer(compNormal.transform, "AttemptList", new Vector2(20, -145), new Vector2(220, 310));
            var attTitle = CreateUIText(compNormal.transform, "AttemptTitle", "ATTEMPT", new Vector2(260, -145), new Vector2(440, 28), 18);
            var attBody = CreateUIText(compNormal.transform, "AttemptBody", "", new Vector2(260, -180), new Vector2(440, 270), 14);
            var btnSubmit = CreateUIButton(compFinal.transform, "BtnSubmit", "Nộp đồ án", new Vector2(40, -180), new Vector2(240, 50));
            var btnDelete = CreateUIButton(compFinal.transform, "BtnDelete", "Xóa bản sao & Ngắt kết nối", new Vector2(320, -180), new Vector2(340, 50));
            compPanel.SetActive(false);

            SetPrivateField(compUi, "computerPanel", compPanel);
            SetPrivateField(compUi, "normalTabPanel", compNormal);
            SetPrivateField(compUi, "finalChoicePanel", compFinal);
            SetPrivateField(compUi, "progressText", compProgTxt);
            SetPrivateField(compUi, "submissionSuccessfulBanner", compBanner);
            SetPrivateField(compUi, "codeButton", btnCode);
            SetPrivateField(compUi, "codeActionDef", codeActionDef);
            SetPrivateField(compUi, "attemptListContainer", attContainer);
            SetPrivateField(compUi, "attemptListItemPrefab", uiListItemPrefab);
            SetPrivateField(compUi, "attemptTitleText", attTitle);
            SetPrivateField(compUi, "attemptContentText", attBody);
            SetPrivateField(compUi, "submitProjectButton", btnSubmit);
            SetPrivateField(compUi, "deleteAndDisconnectButton", btnDelete);
            SetPrivateField(compUi, "closeButton", btnCloseComp);

            // PasscodeKeypadUI
            var keypadUi = canvasObj.AddComponent<PasscodeKeypadUI>();
            var keypadPanel = CreateCenteredPanel(canvasObj.transform, "KeypadPanel", new Vector2(340, 420));
            var kpDisplay = CreateUIText(keypadPanel.transform, "Display", "_ _ _ _", new Vector2(20, -20), new Vector2(300, 40), 28);
            var kpStatus = CreateUIText(keypadPanel.transform, "Status", "NHẬP MẬT MÃ 4 CHỮ SỐ:", new Vector2(20, -68), new Vector2(300, 28), 14);
            var numBtns = new Button[10];
            for (int i = 0; i < 10; i++)
            {
                int col = i == 0 ? 1 : (i - 1) % 3;
                int row = i == 0 ? 3 : (i - 1) / 3;
                numBtns[i] = CreateUIButton(keypadPanel.transform, $"Btn_{i}", i.ToString(), new Vector2(35 + col * 95, -110 - row * 60), new Vector2(80, 48));
            }
            var kpClear = CreateUIButton(keypadPanel.transform, "BtnClear", "C", new Vector2(35, -355), new Vector2(80, 44));
            var kpSubmit = CreateUIButton(keypadPanel.transform, "BtnEnter", "OK", new Vector2(130, -355), new Vector2(80, 44));
            var kpClose = CreateUIButton(keypadPanel.transform, "BtnClose", "Đóng", new Vector2(225, -355), new Vector2(80, 44));
            keypadPanel.SetActive(false);

            SetPrivateField(keypadUi, "keypadPanel", keypadPanel);
            SetPrivateField(keypadUi, "inputDisplayText", kpDisplay);
            SetPrivateField(keypadUi, "statusMessageText", kpStatus);
            SetPrivateField(keypadUi, "numberButtons", numBtns);
            SetPrivateField(keypadUi, "clearButton", kpClear);
            SetPrivateField(keypadUi, "submitButton", kpSubmit);
            SetPrivateField(keypadUi, "closeButton", kpClose);

            // DialogueRunner
            var dlgRunner = canvasObj.AddComponent<DialogueRunner>();
            var dlgPanel = CreateUIPanel(canvasObj.transform, "DialoguePanel", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(760, 200), new Color(0.05f, 0.05f, 0.08f, 0.92f));
            var spkTxt = CreateUIText(dlgPanel.transform, "Speaker", "", new Vector2(20, -12), new Vector2(720, 28), 18);
            var cntTxt = CreateUIText(dlgPanel.transform, "Content", "", new Vector2(20, -45), new Vector2(720, 75), 16);
            var dlgChoices = CreateVerticalListContainer(dlgPanel.transform, "ChoicesContainer", new Vector2(20, -125), new Vector2(720, 65));
            dlgPanel.SetActive(false);
            SetPrivateField(dlgRunner, "dialoguePanel", dlgPanel);
            SetPrivateField(dlgRunner, "speakerLabel", spkTxt);
            SetPrivateField(dlgRunner, "contentLabel", cntTxt);
            SetPrivateField(dlgRunner, "choicesContainer", dlgChoices);
            SetPrivateField(dlgRunner, "choiceItemPrefab", uiListItemPrefab);

            // PhoneUI
            var phoneUi = canvasObj.AddComponent<PhoneUI>();
            var phonePanel = CreateCenteredPanel(canvasObj.transform, "PhonePanel", new Vector2(440, 360));
            var phSender = CreateUIText(phonePanel.transform, "Sender", "", new Vector2(20, -20), new Vector2(400, 30), 16);
            var phBody = CreateUIText(phonePanel.transform, "Body", "", new Vector2(20, -60), new Vector2(400, 70), 18);
            var phOptions = CreateVerticalListContainer(phonePanel.transform, "OptionsContainer", new Vector2(20, -145), new Vector2(400, 180));
            phonePanel.SetActive(false);
            SetPrivateField(phoneUi, "phonePanel", phonePanel);
            SetPrivateField(phoneUi, "senderText", phSender);
            SetPrivateField(phoneUi, "messageBodyText", phBody);
            SetPrivateField(phoneUi, "optionsContainer", phOptions);
            SetPrivateField(phoneUi, "optionPrefab", uiListItemPrefab);

            // JournalUI (J) & MemoryUI (M)
            var journalUi = canvasObj.AddComponent<JournalUI>();
            var jPanel = CreateCenteredPanel(canvasObj.transform, "JournalPanel", new Vector2(680, 440));
            var jCoreBtn = CreateUIButton(jPanel.transform, "BtnCoreTab", "Manh mối Cốt lõi", new Vector2(20, -20), new Vector2(180, 36));
            var jMinorBtn = CreateUIButton(jPanel.transform, "BtnMinorTab", "Manh mối Phụ", new Vector2(210, -20), new Vector2(180, 36));
            var jCloseBtn = CreateUIButton(jPanel.transform, "BtnCloseJournal", "Đóng", new Vector2(560, -20), new Vector2(100, 36));
            var jSummary = CreateUIText(jPanel.transform, "JournalSummary", "", new Vector2(20, -64), new Vector2(640, 26), 14);
            var jList = CreateVerticalListContainer(jPanel.transform, "JournalList", new Vector2(20, -96), new Vector2(240, 320));
            var jTitle = CreateUIText(jPanel.transform, "ClueTitle", "", new Vector2(280, -96), new Vector2(380, 30), 18);
            var jDesc = CreateUIText(jPanel.transform, "ClueDesc", "", new Vector2(280, -135), new Vector2(380, 180), 15);
            var jHint = CreateUIText(jPanel.transform, "ClueHint", "", new Vector2(280, -325), new Vector2(380, 80), 14);
            jPanel.SetActive(false);
            SetPrivateField(journalUi, "journalPanel", jPanel);
            SetPrivateField(journalUi, "coreCluesTabButton", jCoreBtn);
            SetPrivateField(journalUi, "minorCluesTabButton", jMinorBtn);
            SetPrivateField(journalUi, "clueListContainer", jList);
            SetPrivateField(journalUi, "clueListItemPrefab", uiListItemPrefab);
            SetPrivateField(journalUi, "tabSummaryText", jSummary);
            SetPrivateField(journalUi, "selectedClueTitleText", jTitle);
            SetPrivateField(journalUi, "selectedClueDescriptionText", jDesc);
            SetPrivateField(journalUi, "selectedClueHintText", jHint);
            SetPrivateField(journalUi, "closeButton", jCloseBtn);

            var memoryUi = canvasObj.AddComponent<MemoryUI>();
            var mPanel = CreateCenteredPanel(canvasObj.transform, "MemoryPanel", new Vector2(680, 440));
            var mSummary = CreateUIText(mPanel.transform, "MemorySummary", "", new Vector2(20, -20), new Vector2(500, 30), 16);
            var mCloseBtn = CreateUIButton(mPanel.transform, "BtnCloseMemory", "Đóng", new Vector2(560, -20), new Vector2(100, 36));
            var mGrid = CreateVerticalListContainer(mPanel.transform, "MemoryGrid", new Vector2(20, -64), new Vector2(220, 350));
            var mTitle = CreateUIText(mPanel.transform, "MemTitle", "", new Vector2(260, -64), new Vector2(400, 30), 18);
            var mTime = CreateUIText(mPanel.transform, "MemTime", "", new Vector2(260, -100), new Vector2(400, 24), 13);
            var mBody = CreateUIText(mPanel.transform, "MemBody", "", new Vector2(260, -130), new Vector2(400, 280), 14);
            mPanel.SetActive(false);
            SetPrivateField(memoryUi, "memoryPanel", mPanel);
            SetPrivateField(memoryUi, "attemptGridContainer", mGrid);
            SetPrivateField(memoryUi, "attemptButtonPrefab", uiListItemPrefab);
            SetPrivateField(memoryUi, "statsSummaryText", mSummary);
            SetPrivateField(memoryUi, "selectedAttemptTitleText", mTitle);
            SetPrivateField(memoryUi, "selectedAttemptTimestampText", mTime);
            SetPrivateField(memoryUi, "selectedAttemptContentText", mBody);
            SetPrivateField(memoryUi, "closeButton", mCloseBtn);

            // EndingUI
            var endingUi = canvasObj.AddComponent<EndingUI>();
            var endPanel = CreateCenteredPanel(canvasObj.transform, "EndingPanel", new Vector2(640, 400));
            var endTitle = CreateUIText(endPanel.transform, "EndTitle", "ENDING", new Vector2(20, -20), new Vector2(600, 40), 28);
            var endSub = CreateUIText(endPanel.transform, "EndSub", "", new Vector2(20, -70), new Vector2(600, 30), 18);
            var endDesc = CreateUIText(endPanel.transform, "EndDesc", "", new Vector2(20, -110), new Vector2(600, 190), 16);
            FitEndingText(endTitle, 20f);
            FitEndingText(endSub, 14f);
            FitEndingText(endDesc, 13f);
            var btnAgain = CreateUIButton(endPanel.transform, "BtnPlayAgain", "Chơi lại", new Vector2(108, -330), new Vector2(200, 44));
            var btnMenu = CreateUIButton(endPanel.transform, "BtnReturnToMenu", "Main Menu", new Vector2(332, -330), new Vector2(200, 44));
            endPanel.SetActive(false);
            SetPrivateField(endingUi, "endingPanel", endPanel);
            SetPrivateField(endingUi, "endingTitleText", endTitle);
            SetPrivateField(endingUi, "endingSubtitleText", endSub);
            SetPrivateField(endingUi, "endingDescriptionText", endDesc);
            SetPrivateField(endingUi, "playAgainButton", btnAgain);
            SetPrivateField(endingUi, "returnToMenuButton", btnMenu);
        }

        private static Transform CreateVerticalListContainer(Transform parent, string name, Vector2 topLeftOffset, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go.transform;
        }

        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = bg;
            return go;
        }

        private static GameObject CreateCenteredPanel(Transform parent, string name, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.94f);
            return go;
        }

        private static void FitEndingText(TextMeshProUGUI text, float minSize)
        {
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.fontSizeMin = minSize;
            text.fontSizeMax = text.fontSize;
            text.enableAutoSizing = true;
        }

        private static TextMeshProUGUI CreateUIText(Transform parent, string name, string text, Vector2 topLeftOffset, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            return tmp;
        }

        private static Button CreateUIButton(Transform parent, string name, string label, Vector2 topLeftOffset, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.22f, 0.28f, 0.38f, 1f);

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 16;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            return go.GetComponent<Button>();
        }

        // ─── Utility Helpers ─────────────────────────────────────────────────────

        private static Sprite LoadSprite(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string folderName = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void SetPrivateField(UnityEngine.Object target, string fieldName, object value)
        {
            if (target == null)
            {
                return;
            }

            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                return;
            }

            switch (value)
            {
                case string s:
                    prop.stringValue = s;
                    break;
                case float f:
                    prop.floatValue = f;
                    break;
                case int i:
                    prop.intValue = i;
                    break;
                case bool b:
                    prop.boolValue = b;
                    break;
                case UnityEngine.Object obj:
                    prop.objectReferenceValue = obj;
                    break;
                case UnityEngine.Object[] objArray:
                    prop.arraySize = objArray.Length;
                    for (int idx = 0; idx < objArray.Length; idx++)
                    {
                        prop.GetArrayElementAtIndex(idx).objectReferenceValue = objArray[idx];
                    }
                    break;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
