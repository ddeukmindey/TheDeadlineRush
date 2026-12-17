using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeadlineRush.UI
{
    [DisallowMultipleComponent]
    public sealed class AttemptListTextNumberer : MonoBehaviour
    {
        [Tooltip("Số thứ tự ATTEMPT cố định (1..28). Để 0 nếu muốn tự nhận diện từ tên/thứ tự sibling.")]
        [SerializeField] private int attemptNumber;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private string unlockedFormat = "ATTEMPT_{0:00}";
        [SerializeField] private string keyUnlockedFormat = "ATTEMPT_{0:00}";
        [SerializeField] private string lockedFormat = "ATTEMPT_{0:00} [???]";

        private int _runtimeAttemptNumber;
        private bool _isUnlocked;
        private bool _isKeyAttempt;

        public int AttemptNumber
        {
            get
            {
                if (attemptNumber > 0) return attemptNumber;
                if (_runtimeAttemptNumber > 0) return _runtimeAttemptNumber;
                return ResolveFallbackAttemptNumber();
            }
        }

        private void Awake()
        {
            if (label == null)
            {
                label = GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (_runtimeAttemptNumber <= 0)
            {
                _runtimeAttemptNumber = AttemptNumber;
            }
            ApplyText();
        }

        private void OnEnable()
        {
            if (AttemptNumber > 0)
            {
                ApplyText();
            }
        }

        public void SetAttempt(int number, bool isUnlocked, bool isKeyAttempt)
        {
            _runtimeAttemptNumber = number;
            _isUnlocked = isUnlocked;
            _isKeyAttempt = isKeyAttempt;
            ApplyText();
        }

        public void ApplyText()
        {
            if (label == null)
            {
                label = GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (label == null)
            {
                Debug.LogWarning("[AttemptListTextNumberer] No TextMeshProUGUI found on attempt item.", this);
                return;
            }

            int resolvedNumber = AttemptNumber;
            if (!_isUnlocked)
            {
                label.text = string.Format(lockedFormat, resolvedNumber);
            }
            else if (_isKeyAttempt && !string.IsNullOrEmpty(keyUnlockedFormat))
            {
                label.text = string.Format(keyUnlockedFormat, resolvedNumber);
            }
            else
            {
                label.text = string.Format(unlockedFormat, resolvedNumber);
            }
        }

        [ContextMenu("Apply Attempt Text")]
        private void ApplyAttemptTextFromInspector()
        {
            ApplyText();
        }

        private int ResolveFallbackAttemptNumber()
        {
            string objectName = gameObject.name;
            int openParenthesis = objectName.LastIndexOf('(');
            int closeParenthesis = openParenthesis >= 0 ? objectName.LastIndexOf(')') : -1;

            if (openParenthesis >= 0 && closeParenthesis > openParenthesis)
            {
                string numberText = objectName.Substring(openParenthesis + 1, closeParenthesis - openParenthesis - 1);
                if (int.TryParse(numberText, out int numberedInstance))
                {
                    return numberedInstance + 1;
                }
            }

            if (TryExtractTrailingNumberAfterPrefix(objectName, out int attemptFromName))
            {
                return attemptFromName;
            }

            if (label != null && TryExtractTrailingNumberAfterPrefix(label.text, out int attemptFromLabel))
            {
                return attemptFromLabel;
            }

            if (!objectName.StartsWith("PRE_AttemptFolderItem", System.StringComparison.Ordinal)
                && transform.parent != null
                && transform.parent.childCount > 1)
            {
                return transform.GetSiblingIndex() + 1;
            }

            // Unity leaves the first instance unsuffixed and starts duplicate suffixes at (1).
            return 1;
        }

        private static bool TryExtractTrailingNumberAfterPrefix(string source, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(source)) return false;

            int markerIndex = source.IndexOf('_');
            if (markerIndex < 0) markerIndex = source.IndexOf('#');
            if (markerIndex < 0) return false;

            int start = markerIndex + 1;
            while (start < source.Length && char.IsWhiteSpace(source[start]))
            {
                start++;
            }

            int end = start;
            while (end < source.Length && char.IsDigit(source[end]))
            {
                end++;
            }

            if (end <= start) return false;

            return int.TryParse(source.Substring(start, end - start), out value) && value > 0;
        }
    }
}
