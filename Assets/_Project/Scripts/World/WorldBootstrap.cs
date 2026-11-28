using DeadlineRush.Core;
using DeadlineRush.Systems;
using DeadlineRush.UI;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Khởi tạo hệ thống lõi (GameManager, EventDirector, ActionSystem) trong Scene Game.unity
    /// để các tương tác World (M4/M8) hoạt động đồng bộ ngay khi vào PlayMode.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class WorldBootstrap : MonoBehaviour
    {
        [SerializeField] private bool autoStartNewRunIfNoMainMenu = true;

        private void Awake()
        {
            EnsureCoreManagers();
        }

        private void Start()
        {
            InitializeActionSystemAndEvents();

            if (!autoStartNewRunIfNoMainMenu || GameManager.Instance == null)
            {
                return;
            }

            bool hasActiveMainMenu = MainMenuUI.Instance != null
                                     && MainMenuUI.Instance.gameObject.activeInHierarchy;

            if (!hasActiveMainMenu && GameManager.Instance.CurrentGameState != GameState.Playing)
            {
                GameManager.Instance.StartNewRun();
            }
        }

        private void EnsureCoreManagers()
        {
            if (GameManager.Instance == null && FindAnyObjectByType<GameManager>() == null)
            {
                GameObject gmObj = new GameObject("GameManager");
                gmObj.AddComponent<GameManager>();
            }

            if (FindAnyObjectByType<EventDirector>() == null)
            {
                gameObject.AddComponent<EventDirector>();
            }

            if (ActionSystem.Instance == null && FindAnyObjectByType<ActionSystem>() == null)
            {
                gameObject.AddComponent<ActionSystem>();
            }
        }

        private void InitializeActionSystemAndEvents()
        {
            EventDirector director = FindAnyObjectByType<EventDirector>();
            if (director != null && (director.allEvents == null || director.allEvents.Count == 0))
            {
                director.allEvents = WorldDefinitionCatalog.CreateDefaultGameEvents();
            }

            if (ActionSystem.Instance != null && GameManager.Instance != null)
            {
                ActionSystem.Instance.Initialize(
                    GameManager.Instance.CurrentRun,
                    GameManager.Instance.Memory,
                    director);
            }
        }
    }
}
