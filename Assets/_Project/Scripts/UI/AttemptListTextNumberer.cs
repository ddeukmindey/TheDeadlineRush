using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeadlineRush.UI
{
    [DisallowMultipleComponent]
    public sealed class AttemptListTextNumberer : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private string unlockedFormat = "ATTEMPT_{0:00}";
        [SerializeField] private string lockedFormat = "ATTEMPT_{0:00} [???]";

        private int _attemptNumber;
        private bool _isUnlocked;
        private bool _isKeyAttempt;

        private void Awake()
        {
            if (label == null)
            {
                label = GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (_attemptNumber <= 0)
            {
                _attemptNumber = GetAttemptNumberFromName();
            }
            ApplyText();
        }

        private void OnEnable()
        {
            if (_attemptNumber > 0)
            {
                ApplyText();
            }
        }

        public void SetAttempt(int attemptNumber, bool isUnlocked, bool isKeyAttempt)
        {
            _attemptNumber = attemptNumber;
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

            label.text = _isUnlocked
                ? string.Format(unlockedFormat, _attemptNumber)
                : string.Format(lockedFormat, _attemptNumber);
            label.color = _isUnlocked
                ? (_isKeyAttempt ? Color.yellow : Color.white)
                : Color.gray;
        }

        [ContextMenu("Apply Attempt Text")]
        private void ApplyAttemptTextFromInspector()
        {
            ApplyText();
        }

        private int GetAttemptNumberFromName()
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

            if (label != null)
            {
                string text = label.text;
                int underscoreIndex = text.IndexOf('_');
                if (underscoreIndex >= 0 &&
                    int.TryParse(text.Substring(underscoreIndex + 1).Trim(), out int attemptFromText))
                {
                    return attemptFromText;
                }
            }

            // Unity leaves the first instance unsuffixed and starts duplicate suffixes at (1).
            return 1;
        }
    }
}
