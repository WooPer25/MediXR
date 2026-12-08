using System.Collections.Generic;
using AjnaMed.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AjnaMed.UI
{
    /// <summary>
    /// Controls the Hospital Entrance XR level-selector popup box:
    /// displays 3 level cards at a time inside a clipped ScrollRect for 10 levels.
    /// </summary>
    public class HospitalLevelSelectorUI : MonoBehaviour
    {
        [Header("Scroll & Status")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TextMeshProUGUI scrollRangeText;
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("Card Styling")]
        [SerializeField] private Color normalCardColor = new Color(0.04f, 0.05f, 0.08f, 0.48f);
        [SerializeField] private Color selectedCardColor = new Color(0.75f, 0.85f, 1.0f, 0.42f);

        private readonly List<Button> _levelButtons = new List<Button>();
        private readonly List<string> _levelTitles = new List<string>();
        private int _selectedIndex = -1;
        private int _totalLevels = 10;
        private const int VisibleCount = 3;

        private void Awake()
        {
            CollectLevelButtons();

            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
                scrollRect.onValueChanged.AddListener(_ => UpdateScrollFeedback());
            }

            UpdateScrollFeedback();
        }

        private void CollectLevelButtons()
        {
            _levelButtons.Clear();
            _levelTitles.Clear();

            if (scrollRect == null || scrollRect.content == null)
                return;

            Transform content = scrollRect.content;
            for (int i = 0; i < content.childCount; i++)
            {
                Transform card = content.GetChild(i);
                Button btn = card.GetComponent<Button>();
                if (btn == null) continue;

                int capturedIndex = _levelButtons.Count;
                _levelButtons.Add(btn);

                TextMeshProUGUI titleTmp = card.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
                string title = titleTmp != null ? titleTmp.text : card.name;
                _levelTitles.Add(title);

                btn.onClick.AddListener(() => SelectLevel(capturedIndex));
            }

            _totalLevels = _levelButtons.Count;
        }

        public void SelectLevel(int index)
        {
            if (index < 0 || index >= _levelButtons.Count)
                return;

            _selectedIndex = index;

            for (int i = 0; i < _levelButtons.Count; i++)
            {
                Image img = _levelButtons[i].GetComponent<Image>();
                if (img != null)
                    img.color = (i == _selectedIndex) ? selectedCardColor : normalCardColor;
            }

            if (statusText != null)
            {
                statusText.text = $"Selected: {_levelTitles[index]}";
            }

            if (index == 0)
            {
                Transform selectTag = _levelButtons[index].transform.Find("ActionTag");
                Vector3 originPos = selectTag != null ? selectTag.position : _levelButtons[index].transform.position;
                GlitchTransitionManager.Instance.TransitionToScene("Level01_Injection", originPos);
            }
        }

        private void UpdateScrollFeedback()
        {
            if (scrollRect == null || _totalLevels <= VisibleCount)
                return;

            float norm = Mathf.Clamp01(scrollRect.verticalNormalizedPosition);
            int maxTopIndex = _totalLevels - VisibleCount;
            int topIndex = Mathf.RoundToInt((1f - norm) * maxTopIndex);
            topIndex = Mathf.Clamp(topIndex, 0, maxTopIndex);

            int firstVisible = topIndex + 1;
            int lastVisible = Mathf.Min(topIndex + VisibleCount, _totalLevels);

            if (scrollRangeText != null)
                scrollRangeText.text = $"{firstVisible}-{lastVisible} / {_totalLevels}";
        }
    }
}
