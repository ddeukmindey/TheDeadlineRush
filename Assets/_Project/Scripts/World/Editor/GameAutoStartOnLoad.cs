#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadlineRush.World.Editor
{
    /// <summary>
    /// Tự động kiểm tra/build scene Game.unity (nếu chưa có), mở scene và vào Play Mode
    /// khi người dùng mở project trong Unity Editor.
    /// Không chạy trong batchmode (CI/CLI) và chỉ chạy 1 lần mỗi phiên mở Unity.
    /// </summary>
    [InitializeOnLoad]
    public static class GameAutoStartOnLoad
    {
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string PrefabsWorldFolder = "Assets/_Project/Prefabs/World";
        private const string SessionDoneKey = "DeadlineRush.GameAutoStartOnLoad.Done";
        private const string AutoPlayPrefKey = "DeadlineRush.GameAutoStartOnLoad.AutoPlayEnabled";

        private const string MenuToggleAutoPlay = "Deadline Rush/Auto Start/Auto-Play When Opening Unity";
        private const string MenuRebuildAndPlay = "Deadline Rush/Auto Start/Rebuild Game Scene & Play Now";

        static GameAutoStartOnLoad()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            if (SessionState.GetBool(SessionDoneKey, false))
            {
                EditorApplication.delayCall += EnsureMainMenuOpenedIfUntitled;
                return;
            }

            EditorApplication.delayCall += TryAutoStartOnStartup;
        }

        private static void EnsureMainMenuOpenedIfUntitled()
        {
            if (Application.isBatchMode
                || EditorApplication.isCompiling
                || EditorApplication.isUpdating
                || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (EditorSceneManager.playModeStartScene != null)
            {
                EditorSceneManager.playModeStartScene = null;
            }

            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(activeScene.path) && !activeScene.isDirty && File.Exists(MainMenuScenePath))
            {
                EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            }
        }

        private static void TryAutoStartOnStartup()
        {
            if (Application.isBatchMode || BuildPipeline.isBuildingPlayer)
            {
                return;
            }

            if (SessionState.GetBool(SessionDoneKey, false))
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryAutoStartOnStartup;
                return;
            }

            // Đánh dấu ngay để tránh lặp lại khi domain reload lúc vào/thoát Play Mode.
            SessionState.SetBool(SessionDoneKey, true);

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            try
            {
                EnsureBuiltAndOpened(forceRebuild: false);

                if (IsAutoPlayEnabled() && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    EditorApplication.isPlaying = true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameAutoStartOnLoad] Auto-start failed: {ex}");
            }
        }

        [MenuItem(MenuRebuildAndPlay, false, 20)]
        public static void RebuildAndPlayNow()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[GameAutoStartOnLoad] Vui lòng thoát Play Mode trước khi rebuild scene.");
                return;
            }

            if (!WorldSceneBuilder.ConfirmOverwriteExistingScenes())
            {
                return;
            }

            EnsureBuiltAndOpened(forceRebuild: true);

            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.isPlaying = true;
            }
        }

        [MenuItem(MenuToggleAutoPlay, false, 10)]
        private static void ToggleAutoPlay()
        {
            bool next = !IsAutoPlayEnabled();
            EditorPrefs.SetBool(AutoPlayPrefKey, next);
            Debug.Log($"[GameAutoStartOnLoad] Auto-Play When Opening Unity: {(next ? "ON" : "OFF")}");
        }

        [MenuItem(MenuToggleAutoPlay, true)]
        private static bool ToggleAutoPlayValidate()
        {
            Menu.SetChecked(MenuToggleAutoPlay, IsAutoPlayEnabled());
            return true;
        }

        private static bool IsAutoPlayEnabled()
        {
            return EditorPrefs.GetBool(AutoPlayPrefKey, true);
        }

        private static void EnsureBuiltAndOpened(bool forceRebuild)
        {
            bool needsBuild = forceRebuild
                || !File.Exists(MainMenuScenePath)
                || !File.Exists(GameScenePath)
                || !Directory.Exists(PrefabsWorldFolder)
                || AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) == null
                || AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath) == null;

            if (needsBuild)
            {
                WorldSceneBuilder.BuildAll();
            }

            EnsureScenesInBuildSettings();

            if (EditorSceneManager.playModeStartScene != null)
            {
                EditorSceneManager.playModeStartScene = null;
            }

            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(activeScene.path) && !activeScene.isDirty && File.Exists(MainMenuScenePath))
            {
                EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            }
        }

        private static void EnsureScenesInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool hasMenuFirst = scenes.Count >= 2
                && scenes[0].enabled
                && string.Equals(scenes[0].path, MainMenuScenePath, StringComparison.OrdinalIgnoreCase)
                && scenes[1].enabled
                && string.Equals(scenes[1].path, GameScenePath, StringComparison.OrdinalIgnoreCase);

            if (hasMenuFirst)
            {
                return;
            }

            scenes.RemoveAll(s =>
                string.Equals(s.path, MainMenuScenePath, StringComparison.OrdinalIgnoreCase)
                || string.Equals(s.path, GameScenePath, StringComparison.OrdinalIgnoreCase));

            scenes.Insert(0, new EditorBuildSettingsScene(GameScenePath, true));
            scenes.Insert(0, new EditorBuildSettingsScene(MainMenuScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
