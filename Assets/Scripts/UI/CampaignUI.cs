using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class CampaignUI : MonoBehaviour
    {
        [SerializeField] private Button[] levels;
        [SerializeField] private TMP_Text[] states;
        [SerializeField] private TMP_Text[] titles;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private TMP_Text selectedTitle;
        [SerializeField] private TMP_Text selectedDetails;
        [SerializeField] private Button start;
        [SerializeField] private Button back;
        [SerializeField] private ScrollRect levelScroll;
        private Image[] selectionAccents;
        private GameManager game;
        private int selectedLevel = 1;

        public int SelectedLevel => selectedLevel;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Heading(transform, L10n.Tr("Кампания цитат", "Quote campaign"), L10n.Tr("Собирай мысли великих по словам", "Build famous quotes one word at a time"), font);
            summary = UIFactory.Label("Summary", transform, "", .08f, .782f, .92f, .814f, 28, font, UIFactory.Cyan, TextAlignmentOptions.Left);
            levelScroll = UIFactory.ScrollList("LevelList", transform, .075f, .343f, .925f, .778f, out var content);
            levels = new Button[ProgressionService.LevelCount];
            states = new TMP_Text[levels.Length];
            titles = new TMP_Text[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                var row = UIFactory.ListRow("Level_" + (i + 1).ToString("00"), content, 144, sprite);
                var image = row.GetComponent<Image>();
                image.raycastTarget = true;
                levels[i] = row.gameObject.AddComponent<Button>();
                levels[i].targetGraphic = image;
                titles[i] = UIFactory.Label("Title", row, (i + 1) + " • " + CampaignCatalog.Get(i + 1).QuoteAuthor, .055f, .50f, .94f, .88f, 34, font, UIFactory.White, TextAlignmentOptions.Left);
                states[i] = UIFactory.Label("State", row, L10n.Tr("Закрыт", "Locked"), .055f, .10f, .94f, .49f, 29, font, UIFactory.Muted, TextAlignmentOptions.Left);
                UIButtonFeedback.Apply(levels[i], row.GetComponent<Shadow>());
            }
            UIFactory.Card("SelectedCard", transform, .08f, .171f, .92f, .323f, sprite);
            selectedTitle = UIFactory.Label("SelectedTitle", transform, L10n.Tr("Уровень 1", "Level 1"), .12f, .270f, .88f, .313f, 32, font, UIFactory.White, TextAlignmentOptions.Left);
            selectedDetails = UIFactory.Label("SelectedDetails", transform, "", .12f, .180f, .88f, .269f, 26, font, UIFactory.Muted, TextAlignmentOptions.Left);
            selectedDetails.fontSizeMin = 20;
            start = UIFactory.Button("Start", transform, L10n.Tr("Начать • 1 энергия", "Play • 1 energy"), .08f, .092f, .92f, .158f, font, sprite, UIFactory.Cyan, 38, true);
            back = UIFactory.Button("Back", transform, L10n.Tr("Назад", "Back"), .08f, .019f, .92f, .079f, font, sprite, UIFactory.PanelColor, 34);
            ApplyVisualStyle();
        }

        public void Initialize(GameUI ui, GameManager manager)
        {
            game = manager;
            ApplyVisualStyle();
            for (int i = 0; i < levels.Length; i++)
            {
                int level = i + 1;
                levels[i].onClick.AddListener(() => { game.PlayButtonClick(); selectedLevel = level; Refresh(game); });
            }
            start.onClick.AddListener(() => { game.PlayButtonClick(); game.StartLevel(selectedLevel); });
            back.onClick.AddListener(ui.CloseLocalScreen);
        }

        private void ApplyVisualStyle()
        {
            // Apply the same spacing to existing serialized screens and new layouts.
            UIFactory.PolishScreenHeader(transform);
            SetBounds(summary.transform, .08f, .781f, .92f, .818f);
            StyleLabel(summary, 37, UIFactory.Muted);
            summary.textWrappingMode = TextWrappingModes.NoWrap;
            SetBounds(levelScroll.transform, .075f, .415f, .925f, .763f);

            var selectedCard = transform.Find("SelectedCard");
            SetBounds(selectedCard, .08f, .224f, .92f, .395f);
            if (selectedCard && selectedCard.TryGetComponent<Image>(out var cardImage))
            {
                cardImage.color = UIFactory.PanelColor;
                cardImage.raycastTarget = false;
                var shadow = selectedCard.GetComponent<Shadow>();
                if (shadow) shadow.enabled = false;
            }
            SetBounds(selectedTitle.transform, .12f, .352f, .88f, .383f);
            StyleLabel(selectedTitle, 38, UIFactory.White);
            selectedTitle.fontStyle = FontStyles.Bold;
            selectedTitle.textWrappingMode = TextWrappingModes.NoWrap;
            SetBounds(selectedDetails.transform, .11f, .231f, .89f, .349f);
            StyleLabel(selectedDetails, 37, UIFactory.Muted);
            selectedDetails.alignment = TextAlignmentOptions.TopLeft;
            selectedDetails.lineSpacing = 3;

            // Separate full-width actions retain comfortable phone touch targets.
            SetBounds(start.transform, .08f, .120f, .92f, .202f);
            SetBounds(back.transform, .08f, .026f, .92f, .104f);
            StyleButton(start, UIFactory.Cyan, UIFactory.Background, 42, true);
            StyleButton(back, UIFactory.PanelColor, UIFactory.White, 38);

            selectionAccents = new Image[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                var row = levels[i].transform;
                var face = levels[i].GetComponent<Image>();
                face.color = UIFactory.PanelColor;
                face.raycastTarget = true;
                var shadow = row.GetComponent<Shadow>();
                if (shadow) shadow.enabled = false;
                SetBounds(titles[i].transform, .06f, .50f, .94f, .88f);
                StyleLabel(titles[i], 40, UIFactory.White);
                titles[i].textWrappingMode = TextWrappingModes.NoWrap;
                SetBounds(states[i].transform, .06f, .10f, .94f, .49f);
                StyleLabel(states[i], 36, UIFactory.Muted);
                states[i].textWrappingMode = TextWrappingModes.NoWrap;
                var accent = row.Find("SelectionAccent");
                if (!accent)
                    accent = UIFactory.Panel("SelectionAccent", row, .014f, .16f, .024f, .84f, UIFactory.Cyan, face.sprite);
                selectionAccents[i] = accent.GetComponent<Image>();
                selectionAccents[i].raycastTarget = false;
                accent.gameObject.SetActive(i + 1 == selectedLevel);
                UIButtonFeedback.Apply(levels[i], shadow);
            }
        }

        private static void StyleLabel(TMP_Text label, float size, Color color)
        {
            label.color = color;
            UIFactory.SetFontRange(label, size * .82f, size);
            label.raycastTarget = false;
        }

        private static void StyleButton(Button button, Color face, Color text, float size, bool primary = false)
        {
            var image = button.GetComponent<Image>();
            image.color = face;
            image.raycastTarget = true;
            var caption = button.transform.Find("Caption").GetComponent<TMP_Text>();
            StyleLabel(caption, size, text);
            caption.fontStyle = primary ? FontStyles.Bold : FontStyles.Normal;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            var rim = button.transform.Find("TopRim");
            if (rim) rim.gameObject.SetActive(false);
            var shadow = button.GetComponent<Shadow>();
            if (shadow) shadow.enabled = primary;
            UIButtonFeedback.Apply(button, shadow);
        }

        private static void SetBounds(Transform target, float left, float bottom, float right, float top)
        {
            if (!(target is RectTransform rect)) return;
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public void SelectNextLevel() { selectedLevel = Mathf.Clamp(game.Progression.UnlockedLevel, 1, ProgressionService.LevelCount); }

        private void OnEnable()
        {
            if (Application.isPlaying && levelScroll) StartCoroutine(UIFactory.RevealRow(levelScroll, selectedLevel - 1, 144));
        }

        public void Refresh(GameManager manager)
        {
            var progress = manager.Progression;
            summary.text = progress.CompletedLevels + " / " + ProgressionService.LevelCount + L10n.Tr(" пройдено   •   Звёзды ", " completed   •   Stars ") + progress.TotalStars + " / " + (ProgressionService.LevelCount * 3);
            for (int i = 0; i < levels.Length; i++)
            {
                int id = i + 1;
                bool unlocked = id <= progress.UnlockedLevel;
                int stars = progress.GetBestStars(id);
                bool selected = id == selectedLevel;
                titles[i].text = id + " • " + CampaignCatalog.Get(id).QuoteAuthor;
                titles[i].color = unlocked ? UIFactory.White : UIFactory.Muted;
                titles[i].fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                levels[i].interactable = unlocked;
                levels[i].GetComponent<Image>().color = selected ? UIFactory.SelectedPanelColor : UIFactory.PanelColor;
                if (selectionAccents != null && selectionAccents[i]) selectionAccents[i].gameObject.SetActive(selected);
                states[i].text = !unlocked ? L10n.Tr("Откроется после уровня ", "Unlocks after level ") + i : stars > 0 ? L10n.Tr("Пройден • Звёзды ", "Completed • Stars ") + stars + " / 3" : L10n.Tr("Доступен • 1 энергия", "Ready • 1 energy");
                states[i].color = selected ? UIFactory.Cyan : stars > 0 ? UIFactory.Green : UIFactory.Muted;
            }
            var definition = CampaignCatalog.Get(selectedLevel);
            selectedTitle.text = L10n.Tr("Уровень ", "Level ") + selectedLevel + " • " + definition.QuoteAuthor;
            selectedDetails.text = "«" + definition.QuoteText + "»\n" + definition.RequiredWords + L10n.Tr(" слов   •   ", " words   •   ") + definition.ObstacleCount + L10n.Tr(" блоков   •   ", " blocks   •   ") +
                definition.Title;
            start.interactable = selectedLevel <= progress.UnlockedLevel;
        }
    }
}
