#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using DeadlineRush.Core;
using DeadlineRush.Systems;
using DeadlineRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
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
        private const string UIPrefabsRoot = "Assets/_Project/Prefabs/UI";
        private const string DefinitionsRoot = "Assets/_Project/Prefabs/World/Definitions";
        private const string ScenesRoot = "Assets/_Project/Scenes";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string ArtRoot = "Assets/_Project/Art/Placeholders";
        private const string AnimationsRoot = "Assets/_Project/Art/Animations";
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
            EnsureFolder(UIPrefabsRoot);
            EnsureFolder(DefinitionsRoot);
            EnsureFolder(ScenesRoot);

            var actions = CreateOrUpdateActionAssets();
            var prefabs = CreateOrUpdateWorldPrefabs(actions);
            BuildMainMenuScene(prefabs.UIListItem);
            BuildGameScene(actions, prefabs);
            UpdateBuildSettingsScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Agent C] Built World/UI Prefabs, MainMenu.unity, and Game.unity successfully.");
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

            var playerAnimCtrl = CreateWalkAnimatorController($"{AnimationsRoot}/PlayerAnimator.controller", "player_walk");
            var npcAnimCtrl = CreateWalkAnimatorController($"{AnimationsRoot}/NpcAnimator.controller", "npc_walk");

            // Player
            prefabs.Player = BuildAndSavePrefab("PRE_Player", go =>
            {
                go.tag = "Player";
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = pDown;
                sr.sortingOrder = 10;

                var anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = playerAnimCtrl;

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
                var anim = visual.AddComponent<Animator>();
                anim.runtimeAnimatorController = npcAnimCtrl;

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

            // ─── Decorative Props & Carpets (M13c) ────────────────────────
            PopulateRoomDecorations(dorm, hallway, library, lab, canteen, secret);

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

        private static void PopulateRoomDecorations(
            Transform dorm,
            Transform hallway,
            Transform library,
            Transform lab,
            Transform canteen,
            Transform secret)
        {
            Sprite sprCarpet = LoadSprite($"{ArtRoot}/Tiles/tile_carpet.png");
            Sprite sprBookshelf = LoadSprite($"{ArtRoot}/Props/prop_bookshelf.png");
            Sprite sprComputer = LoadSprite($"{ArtRoot}/Props/prop_computer.png");
            Sprite sprCounter = LoadSprite($"{ArtRoot}/Props/prop_counter.png");
            Sprite sprDoor = LoadSprite($"{ArtRoot}/Props/prop_door.png");
            Sprite sprLoopRecord = LoadSprite($"{ArtRoot}/Props/prop_loop_record.png");

            // 1. Dorm (12x8): Thảm trung tâm, thảm chân giường, kệ sách góc trái, cửa trang trí
            PlaceCarpet(dorm, "Decor_DormCarpet", sprCarpet, new Vector2(0f, -0.7f), new Vector2(4.5f, 2.4f), new Color(0.72f, 0.52f, 0.42f, 0.85f));
            PlaceCarpet(dorm, "Decor_DormBedRug", sprCarpet, new Vector2(3.2f, 1.0f), new Vector2(2.0f, 0.9f), new Color(0.55f, 0.62f, 0.72f, 0.85f));
            PlaceDecorProp(dorm, "Decor_DormBookshelf", sprBookshelf, new Vector3(-4.4f, 2.4f, 0f), new Vector2(1.4f, 0.9f));
            PlaceDecorProp(dorm, "Decor_DoorToHallway", sprDoor, new Vector3(5.6f, 0f, 0f), null, null, 3);
            PlaceDecorProp(dorm, "Decor_DoorToCanteen", sprDoor, new Vector3(-5.6f, 0f, 0f), null, null, 3);

            // 2. Hallway (16x6): Thảm hành lang chạy dài, kệ/tủ và bàn trực dọc tường, cửa các phòng
            PlaceCarpet(hallway, "Decor_HallwayRunner", sprCarpet, new Vector2(0f, 0f), new Vector2(12.2f, 1.4f), new Color(0.58f, 0.22f, 0.24f, 0.85f));
            PlaceDecorProp(hallway, "Decor_HallwayShelfLeft", sprBookshelf, new Vector3(-4.2f, 2.1f, 0f), new Vector2(1.4f, 0.8f));
            PlaceDecorProp(hallway, "Decor_HallwayShelfRight", sprBookshelf, new Vector3(3.0f, 2.1f, 0f), new Vector2(1.4f, 0.8f));
            PlaceDecorProp(hallway, "Decor_HallwayCounterLeft", sprCounter, new Vector3(-4.2f, -2.1f, 0f), new Vector2(1.6f, 0.8f));
            PlaceDecorProp(hallway, "Decor_HallwayCounterRight", sprCounter, new Vector3(3.4f, -2.1f, 0f), new Vector2(1.6f, 0.8f));
            PlaceDecorProp(hallway, "Decor_DoorToDorm", sprDoor, new Vector3(-7.6f, 0f, 0f), null, null, 3);
            PlaceDecorProp(hallway, "Decor_DoorToLibrary", sprDoor, new Vector3(0f, 2.75f, 0f), null, null, 3);
            PlaceDecorProp(hallway, "Decor_DoorToLab", sprDoor, new Vector3(0f, -2.75f, 0f), null, null, 3);

            // 3. Library (12x8): Thảm đọc sách, dãy kệ sách 2 bên, bàn đọc & máy tra cứu
            PlaceCarpet(library, "Decor_LibraryCarpet", sprCarpet, new Vector2(0f, -0.3f), new Vector2(5.6f, 3.0f), new Color(0.22f, 0.45f, 0.38f, 0.85f));
            PlaceDecorProp(library, "Decor_LibraryShelfTopL", sprBookshelf, new Vector3(-3.6f, 2.2f, 0f), new Vector2(1.4f, 0.9f));
            PlaceDecorProp(library, "Decor_LibraryShelfTopR", sprBookshelf, new Vector3(3.6f, 2.2f, 0f), new Vector2(1.4f, 0.9f));
            PlaceDecorProp(library, "Decor_LibraryShelfSideL", sprBookshelf, new Vector3(-4.6f, -0.4f, 0f), new Vector2(1.2f, 0.9f));
            PlaceDecorProp(library, "Decor_LibraryShelfSideR", sprBookshelf, new Vector3(4.6f, -0.4f, 0f), new Vector2(1.2f, 0.9f));
            PlaceDecorProp(library, "Decor_LibraryTableL", sprCounter, new Vector3(-2.6f, -1.6f, 0f), new Vector2(1.6f, 0.8f));
            PlaceDecorProp(library, "Decor_LibraryTableR", sprCounter, new Vector3(2.6f, -1.6f, 0f), new Vector2(1.6f, 0.8f));
            PlaceDecorProp(library, "Decor_LibraryTerminalL", sprComputer, new Vector3(-4.2f, -2.7f, 0f), new Vector2(1.1f, 0.8f));
            PlaceDecorProp(library, "Decor_LibraryTerminalR", sprComputer, new Vector3(4.2f, -2.7f, 0f), new Vector2(1.1f, 0.8f));
            PlaceDecorProp(library, "Decor_DoorLibraryToHallway", sprDoor, new Vector3(0f, -3.6f, 0f), null, null, 3);

            // 4. Lab (12x8): Thảm phòng máy, dãy máy trạm phụ, bàn thí nghiệm, tủ tài liệu
            PlaceCarpet(lab, "Decor_LabCarpet", sprCarpet, new Vector2(0f, -0.4f), new Vector2(5.4f, 2.8f), new Color(0.22f, 0.35f, 0.55f, 0.85f));
            PlaceDecorProp(lab, "Decor_LabCompBottomL", sprComputer, new Vector3(-3.4f, -2.2f, 0f), new Vector2(1.1f, 0.8f));
            PlaceDecorProp(lab, "Decor_LabCompBottomR", sprComputer, new Vector3(3.4f, -2.2f, 0f), new Vector2(1.1f, 0.8f));
            PlaceDecorProp(lab, "Decor_LabCompMidL", sprComputer, new Vector3(-4.2f, 0.6f, 0f), new Vector2(1.1f, 0.8f));
            PlaceDecorProp(lab, "Decor_LabCompMidR", sprComputer, new Vector3(4.2f, 0.6f, 0f), new Vector2(1.1f, 0.8f));
            PlaceDecorProp(lab, "Decor_LabBenchL", sprCounter, new Vector3(-2.4f, 0.6f, 0f), new Vector2(1.5f, 0.8f));
            PlaceDecorProp(lab, "Decor_LabBenchR", sprCounter, new Vector3(2.4f, 0.6f, 0f), new Vector2(1.5f, 0.8f));
            PlaceDecorProp(lab, "Decor_LabShelfTopL", sprBookshelf, new Vector3(-4.4f, 2.6f, 0f), new Vector2(1.3f, 0.8f));
            PlaceDecorProp(lab, "Decor_LabShelfTopR", sprBookshelf, new Vector3(4.4f, 2.6f, 0f), new Vector2(1.3f, 0.8f));
            PlaceDecorProp(lab, "Decor_DoorLabToHallway", sprDoor, new Vector3(0f, 3.6f, 0f), null, null, 3);

            // 5. Canteen (12x8): Thảm khu vực ăn uống, quầy phục vụ mở rộng, bàn ăn, tủ đồ
            PlaceCarpet(canteen, "Decor_CanteenCarpet", sprCarpet, new Vector2(0.5f, -1.3f), new Vector2(5.2f, 2.8f), new Color(0.65f, 0.52f, 0.32f, 0.8f));
            PlaceDecorProp(canteen, "Decor_CanteenCounterExt", sprCounter, new Vector3(1.6f, 2.0f, 0f), new Vector2(1.8f, 0.8f));
            PlaceDecorProp(canteen, "Decor_CanteenTable1", sprCounter, new Vector3(-0.6f, -1.8f, 0f), new Vector2(1.6f, 0.8f));
            PlaceDecorProp(canteen, "Decor_CanteenTable2", sprCounter, new Vector3(2.2f, -1.8f, 0f), new Vector2(1.6f, 0.8f));
            PlaceDecorProp(canteen, "Decor_CanteenShelfL", sprBookshelf, new Vector3(-4.8f, 2.2f, 0f), new Vector2(1.2f, 0.8f));
            PlaceDecorProp(canteen, "Decor_CanteenShelfR", sprBookshelf, new Vector3(4.2f, 2.4f, 0f), new Vector2(1.2f, 0.8f));
            PlaceDecorProp(canteen, "Decor_DoorCanteenToDorm", sprDoor, new Vector3(5.6f, 0f, 0f), null, null, 3);

            // 6. SecretArea (10x8): Thảm trung tâm tối màu, máy trạm & kệ hồ sơ mật
            PlaceCarpet(secret, "Decor_SecretCarpet", sprCarpet, new Vector2(1.2f, 0f), new Vector2(4.6f, 3.4f), new Color(0.35f, 0.20f, 0.45f, 0.85f));
            PlaceDecorProp(secret, "Decor_SecretTerminalTop", sprComputer, new Vector3(2.4f, 2.3f, 0f), new Vector2(1.1f, 0.8f), new Color(0.8f, 0.85f, 1f, 1f));
            PlaceDecorProp(secret, "Decor_SecretTerminalBottom", sprLoopRecord, new Vector3(2.4f, -2.3f, 0f), new Vector2(1.2f, 0.8f), new Color(0.85f, 0.75f, 1f, 1f));
            PlaceDecorProp(secret, "Decor_SecretShelfTop", sprBookshelf, new Vector3(-1.8f, 2.5f, 0f), new Vector2(1.3f, 0.8f), new Color(0.75f, 0.75f, 0.85f, 1f));
            PlaceDecorProp(secret, "Decor_SecretShelfBottom", sprBookshelf, new Vector3(-1.8f, -2.5f, 0f), new Vector2(1.3f, 0.8f), new Color(0.75f, 0.75f, 0.85f, 1f));
            PlaceDecorProp(secret, "Decor_DoorSecretToHallway", sprDoor, new Vector3(-4.6f, 0f, 0f), null, null, 3);
        }

        private static void PlaceCarpet(Transform parent, string name, Sprite carpetSprite, Vector2 localPos, Vector2 size, Color tint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = carpetSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = 1;
        }

        private static void PlaceDecorProp(
            Transform parent,
            string name,
            Sprite sprite,
            Vector3 localPos,
            Vector2? colliderSize = null,
            Color? tint = null,
            int sortingOrder = 5)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            if (tint.HasValue)
            {
                sr.color = tint.Value;
            }

            if (colliderSize.HasValue)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = false;
                col.size = colliderSize.Value;
            }
        }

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
            var stressRedBorder = CreateStressRedBorder(canvasObj.transform);
            var hudPanel = CreateUIPanel(canvasObj.transform, "HUD_Panel", new Vector2(0, 1), new Vector2(0, 1), new Vector2(15, -15), new Vector2(360, 195), new Color(0, 0, 0, 0.60f));
            var hud = canvasObj.AddComponent<HUDController>();
            var clockTxt = CreateUIText(hudPanel.transform, "ClockText", "18:00", new Vector2(10, -8), new Vector2(140, 32), 24);
            var shortcutTxt = CreateUIText(hudPanel.transform, "ShortcutHintText", "[J] Nhật ký  |  [M] Ký ức  |  [Esc] Tạm dừng", new Vector2(120, -14), new Vector2(232, 22), 11);
            shortcutTxt.color = new Color(0.75f, 0.82f, 0.92f, 0.9f);
            shortcutTxt.alignment = TextAlignmentOptions.MidlineRight;

            var progTxt = CreateUIText(hudPanel.transform, "ProgressText", "Tiến độ: 0%", new Vector2(10, -44), new Vector2(150, 22), 14);
            var progSlider = CreateHUDSlider(hudPanel.transform, "ProgressSlider", new Vector2(165, -48), new Vector2(180, 14), new Color(0.25f, 0.65f, 0.95f, 1f), 0f, 100f, false);

            var engTxt = CreateUIText(hudPanel.transform, "EnergyText", "Energy: 100/100", new Vector2(10, -76), new Vector2(150, 22), 14);
            var (engSlider, engFill) = CreateHUDSliderWithFill(hudPanel.transform, "EnergySlider", new Vector2(165, -80), new Vector2(180, 14), Color.green, 100f, 100f, false);

            var strTxt = CreateUIText(hudPanel.transform, "StressText", "Stress: 10/100", new Vector2(10, -108), new Vector2(150, 22), 14);
            var (strSlider, strFill) = CreateHUDSliderWithFill(hudPanel.transform, "StressSlider", new Vector2(165, -112), new Vector2(180, 14), Color.yellow, 10f, 100f, false);

            var exhaustedWarn = CreateUIPanel(hudPanel.transform, "ExhaustedWarning", new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -140), new Vector2(340, 26), new Color(0.7f, 0.1f, 0.1f, 0.85f));
            var exhaustedTxt = CreateUIText(exhaustedWarn.transform, "WarnText", "CẢNH BÁO: Bạn đang kiệt sức!", new Vector2(8, -2), new Vector2(324, 22), 13);
            exhaustedTxt.alignment = TextAlignmentOptions.Center;
            exhaustedTxt.fontStyle = FontStyles.Bold;
            exhaustedWarn.SetActive(false);

            // Room Name Banner (Top-Center)
            var roomBannerObj = CreateUIPanel(canvasObj.transform, "RoomNamePanel", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(280, 40), new Color(0.05f, 0.06f, 0.10f, 0.80f));
            var roomNameTxt = CreateUIText(roomBannerObj.transform, "RoomNameText", "Phòng KTX", Vector2.zero, Vector2.zero, 20);
            var roomTxtRt = roomNameTxt.GetComponent<RectTransform>();
            roomTxtRt.anchorMin = Vector2.zero;
            roomTxtRt.anchorMax = Vector2.one;
            roomTxtRt.pivot = new Vector2(0.5f, 0.5f);
            roomTxtRt.offsetMin = new Vector2(12, 4);
            roomTxtRt.offsetMax = new Vector2(-12, -4);
            roomNameTxt.alignment = TextAlignmentOptions.Center;
            roomNameTxt.fontStyle = FontStyles.Bold;

            var promptObj = CreateUIPanel(canvasObj.transform, "InteractionPrompt", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(360, 44), new Color(0, 0, 0, 0.75f));
            var promptTxt = CreateUIText(promptObj.transform, "PromptText", "E — Tương tác", new Vector2(10, -8), new Vector2(340, 28), 18);
            var toastObj = CreateUIPanel(canvasObj.transform, "ToastPanel", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -64), new Vector2(560, 48), new Color(0.1f, 0.1f, 0.15f, 0.85f));
            var toastTxt = CreateUIText(toastObj.transform, "ToastText", "", new Vector2(15, -10), new Vector2(530, 30), 16);

            SetPrivateField(hud, "clockText", clockTxt);
            SetPrivateField(hud, "roomNameText", roomNameTxt);
            SetPrivateField(hud, "progressSlider", progSlider);
            SetPrivateField(hud, "progressText", progTxt);
            SetPrivateField(hud, "energySlider", engSlider);
            SetPrivateField(hud, "energyText", engTxt);
            SetPrivateField(hud, "exhaustedWarningObj", exhaustedWarn);
            SetPrivateField(hud, "energyFillImage", engFill);
            SetPrivateField(hud, "stressSlider", strSlider);
            SetPrivateField(hud, "stressText", strTxt);
            SetPrivateField(hud, "stressRedBorderObj", stressRedBorder);
            SetPrivateField(hud, "stressFillImage", strFill);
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
            var attContainer = CreateScrollableListContainer(compNormal.transform, "AttemptList", new Vector2(20, -145), new Vector2(220, 310));
            var attTitle = CreateUIText(compNormal.transform, "AttemptTitle", "ATTEMPT", new Vector2(260, -145), new Vector2(440, 28), 18);
            var attBody = CreateUIText(compNormal.transform, "AttemptBody", "", new Vector2(260, -180), new Vector2(440, 270), 14);
            attBody.textWrappingMode = TextWrappingModes.Normal;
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

            // DialogueRunner (Khung chat hội thoại)
            var dlgRunner = canvasObj.AddComponent<DialogueRunner>();
            var dlgPanel = CreateUIPanel(canvasObj.transform, "DialoguePanel", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(780, 250), new Color(0.05f, 0.06f, 0.10f, 0.94f));
            var dlgHeader = CreateUIPanel(dlgPanel.transform, "SpeakerHeader", new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(260, 30), new Color(0.16f, 0.24f, 0.38f, 0.95f));
            var spkTxt = CreateUIText(dlgHeader.transform, "Speaker", "", new Vector2(10, -3), new Vector2(240, 24), 16);
            spkTxt.fontStyle = FontStyles.Bold;
            spkTxt.color = new Color(0.55f, 0.90f, 1f, 1f);
            var dlgHintTxt = CreateUIText(dlgPanel.transform, "ChatHint", "[W/S] Chọn  |  [E / Enter / Click] Tiếp tục  |  [Esc] Đóng", new Vector2(290, -15), new Vector2(470, 22), 12);
            dlgHintTxt.alignment = TextAlignmentOptions.MidlineRight;
            dlgHintTxt.color = new Color(0.70f, 0.78f, 0.88f, 0.9f);
            var cntTxt = CreateUIText(dlgPanel.transform, "Content", "", new Vector2(20, -48), new Vector2(740, 76), 16);
            cntTxt.textWrappingMode = TextWrappingModes.Normal;
            var dlgChoices = CreateScrollableListContainer(dlgPanel.transform, "ChoicesContainer", new Vector2(20, -128), new Vector2(740, 110));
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
            var jList = CreateScrollableListContainer(jPanel.transform, "JournalList", new Vector2(20, -96), new Vector2(240, 320));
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
            var mGrid = CreateScrollableListContainer(mPanel.transform, "MemoryGrid", new Vector2(20, -64), new Vector2(220, 350));
            var mTitle = CreateUIText(mPanel.transform, "MemTitle", "", new Vector2(260, -64), new Vector2(400, 30), 18);
            mTitle.textWrappingMode = TextWrappingModes.Normal;
            var mTime = CreateUIText(mPanel.transform, "MemTime", "", new Vector2(260, -100), new Vector2(400, 24), 13);
            var mBody = CreateUIText(mPanel.transform, "MemBody", "", new Vector2(260, -130), new Vector2(400, 280), 14);
            mBody.textWrappingMode = TextWrappingModes.Normal;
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
            var endPanel = CreateCenteredPanel(canvasObj.transform, "EndingPanel", new Vector2(720, 480));
            var endTitle = CreateUIText(endPanel.transform, "EndTitle", "ENDING", new Vector2(24, -22), new Vector2(672, 40), 26);
            endTitle.fontStyle = FontStyles.Bold;
            var endSub = CreateUIText(endPanel.transform, "EndSub", "", new Vector2(24, -68), new Vector2(672, 30), 18);
            endSub.color = new Color(0.85f, 0.90f, 0.98f, 1f);
            var endDesc = CreateUIText(endPanel.transform, "EndDesc", "", new Vector2(24, -108), new Vector2(672, 185), 16);
            endDesc.textWrappingMode = TextWrappingModes.Normal;
            var endDetails = CreateUIText(endPanel.transform, "EndDetails", "", new Vector2(24, -305), new Vector2(672, 90), 15);
            endDetails.textWrappingMode = TextWrappingModes.Normal;
            endDetails.color = new Color(0.95f, 0.85f, 0.45f, 1f);
            var btnAgain = CreateUIButton(endPanel.transform, "BtnPlayAgain", "Chơi lại", new Vector2(260, -412), new Vector2(200, 44));
            endPanel.SetActive(false);
            SetPrivateField(endingUi, "endingPanel", endPanel);
            SetPrivateField(endingUi, "endingTitleText", endTitle);
            SetPrivateField(endingUi, "endingSubtitleText", endSub);
            SetPrivateField(endingUi, "endingDescriptionText", endDesc);
            SetPrivateField(endingUi, "endingDetailsText", endDetails);
            SetPrivateField(endingUi, "playAgainButton", btnAgain);

            // CluePopupUI (hiển thị hình ảnh + thông tin chi tiết khi thu thập manh mối)
            var cluePopupUi = canvasObj.AddComponent<CluePopupUI>();
            var cluePanel = CreateCenteredPanel(canvasObj.transform, "CluePopupPanel", new Vector2(640, 360));
            var clueImgFrame = CreateUIPanel(cluePanel.transform, "ClueImageFrame", new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -28), new Vector2(180, 180), new Color(0.14f, 0.16f, 0.22f, 1f));
            var clueImgObj = new GameObject("ClueImage", typeof(RectTransform), typeof(Image));
            clueImgObj.transform.SetParent(clueImgFrame.transform, false);
            var clueImgRt = clueImgObj.GetComponent<RectTransform>();
            clueImgRt.anchorMin = Vector2.zero;
            clueImgRt.anchorMax = Vector2.one;
            clueImgRt.offsetMin = new Vector2(14, 14);
            clueImgRt.offsetMax = new Vector2(-14, -14);
            var clueImg = clueImgObj.GetComponent<Image>();
            clueImg.preserveAspect = true;

            var clueTypeTxt = CreateUIText(cluePanel.transform, "ClueTypeBadge", "MANH MỐI", new Vector2(224, -28), new Vector2(392, 26), 14);
            clueTypeTxt.fontStyle = FontStyles.Bold;
            var clueTitleTxt = CreateUIText(cluePanel.transform, "ClueTitle", "", new Vector2(224, -58), new Vector2(392, 34), 22);
            clueTitleTxt.fontStyle = FontStyles.Bold;
            var clueDescTxt = CreateUIText(cluePanel.transform, "ClueDesc", "", new Vector2(224, -100), new Vector2(392, 145), 16);
            clueDescTxt.textWrappingMode = TextWrappingModes.Normal;
            var clueHintTxt = CreateUIText(cluePanel.transform, "ClueHint", "", new Vector2(24, -225), new Vector2(592, 54), 14);
            clueHintTxt.textWrappingMode = TextWrappingModes.Normal;
            clueHintTxt.color = new Color(0.75f, 0.85f, 0.95f, 1f);
            var btnCloseClue = CreateUIButton(cluePanel.transform, "BtnCloseClue", "Đã hiểu (E / Esc)", new Vector2(210, -294), new Vector2(220, 42));
            cluePanel.SetActive(false);

            SetPrivateField(cluePopupUi, "popupPanel", cluePanel);
            SetPrivateField(cluePopupUi, "clueImage", clueImg);
            SetPrivateField(cluePopupUi, "clueTypeText", clueTypeTxt);
            SetPrivateField(cluePopupUi, "clueTitleText", clueTitleTxt);
            SetPrivateField(cluePopupUi, "clueDescriptionText", clueDescTxt);
            SetPrivateField(cluePopupUi, "clueHintText", clueHintTxt);
            SetPrivateField(cluePopupUi, "closeButton", btnCloseClue);

            var sprFallback = LoadSprite($"{ArtRoot}/UI/icon_interact_e.png");
            var clueEntries = new List<CluePopupUI.ClueSpriteEntry>
            {
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.CluePasscode, sprite = LoadSprite($"{ArtRoot}/Props/prop_door.png"), tint = Color.white },
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.ClueAttemptData, sprite = LoadSprite($"{ArtRoot}/Props/prop_computer.png"), tint = Color.white },
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.ClueLoopRecord, sprite = LoadSprite($"{ArtRoot}/Props/prop_loop_record.png"), tint = Color.white },
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.ClueMinor01, sprite = LoadSprite($"{ArtRoot}/Tiles/tile_carpet.png"), tint = new Color(0.95f, 0.9f, 0.7f, 1f) },
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.ClueMinor02, sprite = LoadSprite($"{ArtRoot}/Characters/npc_idle_down.png"), tint = new Color(0.85f, 0.8f, 0.75f, 1f) },
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.ClueMinor03, sprite = LoadSprite($"{ArtRoot}/Props/prop_computer.png"), tint = new Color(1f, 0.65f, 0.65f, 1f) },
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.ClueMinor04, sprite = LoadSprite($"{ArtRoot}/Characters/npc_idle_down.png"), tint = Color.white },
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.ClueMinor05, sprite = LoadSprite($"{ArtRoot}/Tiles/tile_wall.png"), tint = new Color(0.9f, 0.75f, 0.75f, 1f) },
                new CluePopupUI.ClueSpriteEntry { clueId = ClueSystem.ClueMinor06, sprite = LoadSprite($"{ArtRoot}/Props/prop_phone.png"), tint = new Color(0.7f, 0.95f, 1f, 1f) },
            };
            cluePopupUi.ConfigureVisuals(sprFallback, clueEntries);

            // PauseMenuUI & SettingsUI (Esc trong gameplay)
            var pauseUi = canvasObj.AddComponent<PauseMenuUI>();
            var pausePanel = CreateCenteredPanel(canvasObj.transform, "PauseMenuPanel", new Vector2(360, 300));
            var pauseTitle = CreateUIText(pausePanel.transform, "PauseTitle", "TẠM DỪNG", new Vector2(20, -24), new Vector2(320, 36), 24);
            pauseTitle.alignment = TextAlignmentOptions.Center;
            pauseTitle.fontStyle = FontStyles.Bold;
            var btnResume = CreateUIButton(pausePanel.transform, "BtnResume", "Tiếp tục", new Vector2(60, -90), new Vector2(240, 44));
            var btnPauseSettings = CreateUIButton(pausePanel.transform, "BtnPauseSettings", "Cài đặt", new Vector2(60, -150), new Vector2(240, 44));
            var btnReturnMenu = CreateUIButton(pausePanel.transform, "BtnReturnMenu", "Về Menu chính", new Vector2(60, -210), new Vector2(240, 44));
            pausePanel.SetActive(false);

            SetPrivateField(pauseUi, "pausePanel", pausePanel);
            SetPrivateField(pauseUi, "resumeButton", btnResume);
            SetPrivateField(pauseUi, "settingsButton", btnPauseSettings);
            SetPrivateField(pauseUi, "returnToMenuButton", btnReturnMenu);

            CreateSettingsPanel(canvasObj);

            // Lưu Prefab GameplayUI_Canvas vào Assets/_Project/Prefabs/UI/
            PrefabUtility.SaveAsPrefabAsset(canvasObj, $"{UIPrefabsRoot}/PRE_GameplayUICanvas.prefab");
        }

        private static void BuildMainMenuScene(GameObject uiListItemPrefab)
        {
            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>();

            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObj = new GameObject("MainMenu_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            canvasObj.AddComponent<GraphicRaycaster>();

            var mainMenuUi = canvasObj.AddComponent<MainMenuUI>();
            var menuPanel = CreateCenteredPanel(canvasObj.transform, "MainMenuPanel", new Vector2(520, 450));
            var titleTxt = CreateUIText(menuPanel.transform, "GameTitle", "THE DEADLINE RUSH", new Vector2(20, -32), new Vector2(480, 48), 32);
            titleTxt.alignment = TextAlignmentOptions.Center;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = new Color(0.35f, 0.90f, 1.0f, 1f);

            var subTxt = CreateUIText(menuPanel.transform, "GameSubtitle", "18:00 — 23:59  |  Vòng lặp chạy đồ án", new Vector2(20, -86), new Vector2(480, 28), 16);
            subTxt.alignment = TextAlignmentOptions.Center;
            subTxt.color = new Color(0.75f, 0.80f, 0.90f, 1f);

            // QUY TẮC BẮT BUỘC: Tuyệt đối KHÔNG có nút Continue
            var btnNewGame = CreateUIButton(menuPanel.transform, "BtnNewGame", "Bắt đầu mới (New Game)", new Vector2(120, -145), new Vector2(280, 46));
            var btnMemory = CreateUIButton(menuPanel.transform, "BtnMemory", "Ký ức (ATTEMPT)", new Vector2(120, -206), new Vector2(280, 46));
            var btnSettings = CreateUIButton(menuPanel.transform, "BtnSettings", "Cài đặt (Settings)", new Vector2(120, -267), new Vector2(280, 46));
            var btnExit = CreateUIButton(menuPanel.transform, "BtnExit", "Thoát (Exit)", new Vector2(120, -328), new Vector2(280, 46));

            SetPrivateField(mainMenuUi, "menuPanel", menuPanel);
            SetPrivateField(mainMenuUi, "newGameButton", btnNewGame);
            SetPrivateField(mainMenuUi, "memoryButton", btnMemory);
            SetPrivateField(mainMenuUi, "settingsButton", btnSettings);
            SetPrivateField(mainMenuUi, "exitButton", btnExit);

            CreateMemoryPanel(canvasObj, uiListItemPrefab);
            CreateSettingsPanel(canvasObj);

            PrefabUtility.SaveAsPrefabAsset(canvasObj, $"{UIPrefabsRoot}/PRE_MainMenuCanvas.prefab");
            EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
        }

        private static MemoryUI CreateMemoryPanel(GameObject canvasObj, GameObject uiListItemPrefab)
        {
            var memoryUi = canvasObj.AddComponent<MemoryUI>();
            var mPanel = CreateCenteredPanel(canvasObj.transform, "MemoryPanel", new Vector2(680, 440));
            var mSummary = CreateUIText(mPanel.transform, "MemorySummary", "", new Vector2(20, -20), new Vector2(500, 30), 16);
            var mCloseBtn = CreateUIButton(mPanel.transform, "BtnCloseMemory", "Đóng", new Vector2(560, -20), new Vector2(100, 36));
            var mGrid = CreateScrollableListContainer(mPanel.transform, "MemoryGrid", new Vector2(20, -64), new Vector2(220, 350));
            var mTitle = CreateUIText(mPanel.transform, "MemTitle", "", new Vector2(260, -64), new Vector2(400, 30), 18);
            mTitle.textWrappingMode = TextWrappingModes.Normal;
            var mTime = CreateUIText(mPanel.transform, "MemTime", "", new Vector2(260, -100), new Vector2(400, 24), 13);
            var mBody = CreateUIText(mPanel.transform, "MemBody", "", new Vector2(260, -130), new Vector2(400, 280), 14);
            mBody.textWrappingMode = TextWrappingModes.Normal;
            mPanel.SetActive(false);

            SetPrivateField(memoryUi, "memoryPanel", mPanel);
            SetPrivateField(memoryUi, "attemptGridContainer", mGrid);
            SetPrivateField(memoryUi, "attemptButtonPrefab", uiListItemPrefab);
            SetPrivateField(memoryUi, "statsSummaryText", mSummary);
            SetPrivateField(memoryUi, "selectedAttemptTitleText", mTitle);
            SetPrivateField(memoryUi, "selectedAttemptTimestampText", mTime);
            SetPrivateField(memoryUi, "selectedAttemptContentText", mBody);
            SetPrivateField(memoryUi, "closeButton", mCloseBtn);
            return memoryUi;
        }

        private static void UpdateBuildSettingsScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
        }

        private static SettingsUI CreateSettingsPanel(GameObject canvasObj)
        {
            var settingsUi = canvasObj.AddComponent<SettingsUI>();
            var settingsPanel = CreateCenteredPanel(canvasObj.transform, "SettingsPanel", new Vector2(440, 320));
            var title = CreateUIText(settingsPanel.transform, "SettingsTitle", "CÀI ĐẶT", new Vector2(20, -20), new Vector2(400, 34), 22);
            title.alignment = TextAlignmentOptions.Center;
            title.fontStyle = FontStyles.Bold;

            CreateUIText(settingsPanel.transform, "MusicLabel", "Nhạc nền (Music)", new Vector2(24, -76), new Vector2(160, 24), 15);
            var (musicSlider, _) = CreateHUDSliderWithFill(settingsPanel.transform, "MusicSlider", new Vector2(195, -80), new Vector2(215, 16), new Color(0.35f, 0.8f, 1f, 1f), 0.8f, 1f);

            CreateUIText(settingsPanel.transform, "SfxLabel", "Hiệu ứng (SFX)", new Vector2(24, -124), new Vector2(160, 24), 15);
            var (sfxSlider, _) = CreateHUDSliderWithFill(settingsPanel.transform, "SfxSlider", new Vector2(195, -128), new Vector2(215, 16), new Color(0.35f, 0.8f, 1f, 1f), 0.8f, 1f);

            CreateUIText(settingsPanel.transform, "BrightLabel", "Độ sáng", new Vector2(24, -172), new Vector2(160, 24), 15);
            var (brightSlider, _) = CreateHUDSliderWithFill(settingsPanel.transform, "BrightnessSlider", new Vector2(195, -176), new Vector2(215, 16), new Color(0.95f, 0.85f, 0.45f, 1f), 1.0f, 1.5f);

            var btnBack = CreateUIButton(settingsPanel.transform, "BtnBackSettings", "Quay lại", new Vector2(120, -245), new Vector2(200, 42));
            settingsPanel.SetActive(false);

            SetPrivateField(settingsUi, "settingsPanel", settingsPanel);
            SetPrivateField(settingsUi, "musicVolumeSlider", musicSlider);
            SetPrivateField(settingsUi, "sfxVolumeSlider", sfxSlider);
            SetPrivateField(settingsUi, "brightnessSlider", brightSlider);
            SetPrivateField(settingsUi, "backButton", btnBack);
            return settingsUi;
        }

        private static GameObject CreateStressRedBorder(Transform canvasTransform)
        {
            var border = new GameObject("StressRedBorder", typeof(RectTransform));
            border.transform.SetParent(canvasTransform, false);
            var rt = border.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Color edgeColor = new Color(0.9f, 0.1f, 0.1f, 0.45f);
            float t = 12f;
            CreateEdgeBar(border.transform, "Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -t), Vector2.zero, edgeColor);
            CreateEdgeBar(border.transform, "Bottom", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, t), edgeColor);
            CreateEdgeBar(border.transform, "Left", new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(t, 0), edgeColor);
            CreateEdgeBar(border.transform, "Right", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-t, 0), Vector2.zero, edgeColor);
            border.SetActive(false);
            return border;
        }

        private static void CreateEdgeBar(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }

        private static Slider CreateHUDSlider(Transform parent, string name, Vector2 topLeftOffset, Vector2 size, Color fillColor, float initialVal, float maxVal = 100f, bool interactive = true)
        {
            var (slider, _) = CreateHUDSliderWithFill(parent, name, topLeftOffset, size, fillColor, initialVal, maxVal, interactive);
            return slider;
        }

        private static (Slider slider, Image fillImage) CreateHUDSliderWithFill(
            Transform parent,
            string name,
            Vector2 topLeftOffset,
            Vector2 size,
            Color fillColor,
            float initialVal,
            float maxVal = 100f,
            bool interactive = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bg.GetComponent<Image>();
            bgImg.color = new Color(0.15f, 0.16f, 0.20f, 0.9f);
            bgImg.raycastTarget = interactive;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(2, 2);
            faRt.offsetMax = new Vector2(-2, -2);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            fillImg.color = fillColor;
            fillImg.raycastTarget = interactive;

            var slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = maxVal;
            slider.value = initialVal;
            slider.fillRect = fRt;
            slider.targetGraphic = fillImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.interactable = interactive;
            if (!interactive)
            {
                slider.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            return (slider, fillImg);
        }

        private static AnimatorController CreateWalkAnimatorController(string controllerPath, string clipPrefix)
        {
            if (File.Exists(controllerPath))
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

            var rootSm = controller.layers[0].stateMachine;
            var blendTree = new BlendTree
            {
                name = "WalkBlendTree",
                blendType = BlendTreeType.SimpleDirectional2D,
                blendParameter = "MoveX",
                blendParameterY = "MoveY",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(blendTree, controller);

            var clipDown = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimationsRoot}/{clipPrefix}_down.anim");
            var clipLeft = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimationsRoot}/{clipPrefix}_left.anim");
            var clipRight = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimationsRoot}/{clipPrefix}_right.anim");
            var clipUp = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimationsRoot}/{clipPrefix}_up.anim");

            if (clipDown != null) blendTree.AddChild(clipDown, new Vector2(0f, -1f));
            if (clipLeft != null) blendTree.AddChild(clipLeft, new Vector2(-1f, 0f));
            if (clipRight != null) blendTree.AddChild(clipRight, new Vector2(1f, 0f));
            if (clipUp != null) blendTree.AddChild(clipUp, new Vector2(0f, 1f));

            var walkState = rootSm.AddState("Walk");
            walkState.motion = blendTree;
            rootSm.defaultState = walkState;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Transform CreateScrollableListContainer(Transform parent, string name, Vector2 topLeftOffset, Vector2 size)
        {
            var scrollGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 1f);
            scrollRt.anchorMax = new Vector2(0f, 1f);
            scrollRt.pivot = new Vector2(0f, 1f);
            scrollRt.anchoredPosition = topLeftOffset;
            scrollRt.sizeDelta = size;

            var bgImg = scrollGo.GetComponent<Image>();
            bgImg.color = new Color(0.05f, 0.06f, 0.09f, 0.75f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 25f;
            scroll.viewport = scrollRt;
            scroll.content = contentRt;

            return contentGo.transform;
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
