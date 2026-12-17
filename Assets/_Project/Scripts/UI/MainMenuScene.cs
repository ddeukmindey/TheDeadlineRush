using DeadlineRush.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeadlineRush.UI
{
    public sealed class MainMenuScene : MonoBehaviour
    {
        const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";

        static readonly Color Ink = new Color32(15, 17, 30, 255);
        static readonly Color Cream = new Color32(255, 237, 201, 255);
        static readonly Color Amber = new Color32(245, 176, 102, 255);
        static readonly Color Slate = new Color32(43, 49, 73, 255);

        [SerializeField] Image backdrop;
        [SerializeField] RectTransform menu;
        [SerializeField] Button settingsButton;

        Font _font;
        RectTransform _settings;
        Slider _music;
        Slider _effects;
        Slider _brightness;
        MemoryData _memory;

        void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _memory = GameManager.Instance != null ? GameManager.Instance.Memory : SaveService.Load();
            if (backdrop.sprite != null)
            {
                var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = backdrop.sprite.rect.width / backdrop.sprite.rect.height;
            }
            UpdateBrightness(_memory.brightness);
            _settings = Card((RectTransform)transform, "Settings");
            Label(_settings, "Settings", 0, 125, 320, 52, 38, Cream, FontStyle.Bold);
            _music = MakeSlider("Music", 64, 0f, 1f, value => _memory.musicVolume = value);
            _effects = MakeSlider("Sound effects", -2, 0f, 1f, value => _memory.sfxVolume = value);
            _brightness = MakeSlider("Brightness", -68, 0.15f, 1.4f, value =>
            {
                _memory.brightness = value;
                UpdateBrightness(value);
            });
            MakeButton(_settings, "Back", -151, CloseSettings);
            _settings.gameObject.SetActive(false);
        }

        void Update()
        {
            if (_settings.gameObject.activeSelf && UIInputHelper.IsCancelPressed())
                CloseSettings();
        }

        void OnApplicationQuit() => SaveService.Save(_memory);

        public static void ReturnToMenu()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.ReturnToMainMenu();

            SceneManager.LoadScene(MenuPath, LoadSceneMode.Single);
        }

        public void OpenSettings()
        {
            _music.SetValueWithoutNotify(_memory.musicVolume);
            _effects.SetValueWithoutNotify(_memory.sfxVolume);
            _brightness.SetValueWithoutNotify(_memory.brightness);
            menu.gameObject.SetActive(false);
            _settings.gameObject.SetActive(true);
            _music.Select();
        }

        void CloseSettings()
        {
            SaveService.Save(_memory);
            _settings.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            settingsButton.Select();
        }

        void UpdateBrightness(float value)
        {
            float shade = Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(0.15f, 1f, value));
            backdrop.color = new Color(shade, shade, shade);
        }

        static RectTransform Card(RectTransform parent, string name)
        {
            var card = Box(parent, name, 0, 0, 376, 408);
            Fill(card, "Border", new Color32(150, 104, 81, 255));
            Paint(Box(card, "Panel", 0, 0, 372, 404), new Color32(19, 21, 35, 249));
            Paint(Box(card, "Accent", 0, 200, 372, 4), Amber);
            return card;
        }

        Button MakeButton(RectTransform parent, string caption, float y,
            UnityEngine.Events.UnityAction action)
        {
            var box = Box(parent, caption, 0, y, 292, 46);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = Paint(box, Color.white, true);
            button.colors = ControlColors(Slate, new Color32(81, 88, 121, 255));
            Label(box, caption, 0, 0, 280, 42, 23, Cream, FontStyle.Bold);
            button.onClick.AddListener(action);
            return button;
        }

        Slider MakeSlider(string caption, float y, float min, float max,
            UnityEngine.Events.UnityAction<float> onChanged)
        {
            Label(_settings, caption, 0, y + 17, 292, 25, 19, Cream);
            var box = Box(_settings, caption + " Slider", 0, y - 10, 288, 26);
            Paint(box, Color.clear, true);
            Paint(Box(box, "Track", 0, 0, 288, 8), Slate);

            var range = Box(box, "Handle Range", 0, 0, 266, 26);
            var handle = Box(range, "Handle", 0, 0, 22, 24);
            var slider = box.gameObject.AddComponent<Slider>();
            slider.targetGraphic = Paint(handle, Color.white, true);
            slider.colors = ControlColors(Amber, Cream);
            slider.handleRect = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        static ColorBlock ControlColors(Color normal, Color focus)
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = normal;
            colors.highlightedColor = focus;
            colors.selectedColor = focus;
            colors.pressedColor = Color.Lerp(normal, Ink, 0.25f);
            return colors;
        }

        void Label(RectTransform parent, string caption, float x, float y, float width,
            float height, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var label = Box(parent, caption + " Label", x, y, width, height).gameObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.fontStyle = style;
            label.text = caption;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
        }

        static Image Fill(RectTransform parent, string name, Color color)
        {
            var box = Box(parent, name, 0, 0, 0, 0);
            box.anchorMin = Vector2.zero;
            box.anchorMax = Vector2.one;
            return Paint(box, color);
        }

        static Image Paint(RectTransform box, Color color, bool raycast = false)
        {
            var image = box.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        static RectTransform Box(RectTransform parent, string name, float x, float y,
            float width, float height)
        {
            var box = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(width, height);
            box.anchoredPosition = new Vector2(x, y);
            return box;
        }
    }
}
