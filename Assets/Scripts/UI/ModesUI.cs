using TMPro;
using UnityEngine;

namespace SnakeWords
{
    public sealed class ModesUI : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button classic;
        [SerializeField] private UnityEngine.UI.Button levels;
        [SerializeField] private UnityEngine.UI.Button timed;
        [SerializeField] private UnityEngine.UI.Button daily;
        [SerializeField] private UnityEngine.UI.Button back;
        [SerializeField] private TMP_Text campaignTag;
        private bool initialized;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Heading(transform, L10n.Tr("Режимы игры", "Game modes"), L10n.Tr("Классика и кампания цитат", "Classic and the quote campaign"), font);
            classic = Card("Classic", L10n.Tr("Классика", "Classic"), L10n.Tr("Все буквы на поле. Собирай их по порядку.", "All letters are on the board. Collect them in order."), L10n.Tr("Без энергии • Без ограничения времени", "No energy • No time limit"), .49f, .72f, font, sprite, UIFactory.Cyan);
            levels = Card("Levels", L10n.Tr("Кампания цитат", "Quote campaign"), L10n.Tr("Собирай цитаты известных людей по словам.", "Build famous people's quotes word by word."), "", .23f, .46f, font, sprite, UIFactory.Green);
            campaignTag = levels.transform.Find("Tag").GetComponent<TMP_Text>();
            Refresh();
            back = UIFactory.Button("Back", transform, L10n.Tr("<  В меню", "<  Main menu"), .13f, .052f, .87f, .115f, font, sprite, UIFactory.PanelColor, 37);
        }

        private UnityEngine.UI.Button Card(string name, string title, string description, string tag, float bottom, float top, TMP_FontAsset font, Sprite sprite, Color accent)
        {
            var button = UIFactory.Button(name, transform, string.Empty, .09f, bottom, .91f, top, font, sprite, UIFactory.PanelColor);
            UIFactory.Label("Name", button.transform, title, .075f, .55f, .925f, .88f, 43, font, UIFactory.White, TextAlignmentOptions.Left);
            UIFactory.Label("Description", button.transform, description, .075f, .27f, .925f, .55f, 28, font, UIFactory.Muted, TextAlignmentOptions.Left);
            UIFactory.Label("Tag", button.transform, tag, .075f, .08f, .925f, .27f, 23, font, accent, TextAlignmentOptions.Left);
            return button;
        }

        public void Initialize(GameUI ui, GameManager game)
        {
            if (initialized) return;
            initialized = true;
            if (timed) timed.gameObject.SetActive(false);
            if (daily) daily.gameObject.SetActive(false);
            SetCardBounds(classic, .49f, .72f);
            SetCardBounds(levels, .23f, .46f);
            var subtitle = transform.Find("Subtitle").GetComponent<TMP_Text>();
            subtitle.text = L10n.Tr("Классика и кампания цитат", "Classic and the quote campaign");
            LocalizedCaption.Bind(subtitle, subtitle.text);
            var description = classic.transform.Find("Description").GetComponent<TMP_Text>();
            description.text = L10n.Tr("Все буквы на поле. Собирай их по порядку.", "All letters are on the board. Collect them in order.");
            LocalizedCaption.Bind(description, description.text);
            classic.onClick.AddListener(() => LaunchMode(game, GameMode.Classic));
            levels.onClick.AddListener(ui.OpenCampaign);
            back.onClick.AddListener(ui.CloseLocalScreen);
        }

        private static void SetCardBounds(UnityEngine.UI.Button button, float bottom, float top)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(.09f, bottom);
            rect.anchorMax = new Vector2(.91f, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void LaunchMode(GameManager game, GameMode mode) { game.PlayButtonClick(); game.StartGame(mode); }
        public void Refresh() { if (campaignTag) campaignTag.text = ProgressionService.LevelCount + L10n.Tr(" уровней • 1 энергия за попытку", " levels • 1 energy per try"); }
    }
}
