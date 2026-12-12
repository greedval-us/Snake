using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class PauseUI : MonoBehaviour
    {
        [SerializeField] private Button resume;
        [SerializeField] private Button restart;
        [SerializeField] private Button settings;
        [SerializeField] private Button menu;
        [SerializeField] private TMP_Text statistics;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Label("Heading", transform, L10n.Tr("Пауза", "Paused"), .1f, .686f, .9f, .786f, 88, font, UIFactory.White);
            statistics = UIFactory.Label("Statistics", transform, L10n.Tr("Счёт: 0   |   Длина: 4", "Score: 0   |   Length: 4"), .1f, .625f, .9f, .675f, 40, font, UIFactory.White);
            resume = UIFactory.Button("Resume", transform, L10n.Tr("Продолжить", "Resume"), .13f, .51f, .87f, .59f, font, sprite, UIFactory.Cyan, 42, true);
            restart = UIFactory.Button("Restart", transform, L10n.Tr("Начать заново", "Play again"), .13f, .416f, .87f, .487f, font, sprite, UIFactory.PanelColor, 39);
            settings = UIFactory.Button("Settings", transform, L10n.Tr("Настройки", "Settings"), .13f, .327f, .87f, .398f, font, sprite, UIFactory.PanelColor, 39);
            menu = UIFactory.Button("MainMenu", transform, L10n.Tr("В меню", "Main menu"), .13f, .238f, .87f, .309f, font, sprite, UIFactory.PanelColor, 39);
            UIFactory.Label("Hint", transform, L10n.Tr("Змейка подождёт.", "Your snake can wait."), .1f, .155f, .9f, .21f, 36, font, UIFactory.Muted);
            ApplyLayout();
        }

        private void ApplyLayout()
        {
            var heading = transform.Find("Heading").GetComponent<TMP_Text>();
            UIFactory.SetBounds(heading.transform, .085f, .695f, .915f, .79f);
            heading.alignment = TextAlignmentOptions.Left;
            heading.fontStyle = FontStyles.Bold;
            UIFactory.SetBounds(statistics.transform, .085f, .630f, .915f, .693f);
            statistics.alignment = TextAlignmentOptions.Left;
            statistics.color = UIFactory.Muted;
            UIFactory.SetFontRange(statistics, 34, 42);

            UIFactory.SetBounds(resume.transform, .08f, .484f, .92f, .57f);
            UIFactory.SetBounds(settings.transform, .08f, .391f, .49f, .463f);
            UIFactory.SetBounds(restart.transform, .51f, .391f, .92f, .463f);
            UIFactory.SetBounds(menu.transform, .08f, .283f, .92f, .355f);
            transform.Find("Hint").gameObject.SetActive(false);
        }

        public void Initialize(GameUI ui, GameManager game)
        {
            ApplyLayout();
            resume.onClick.AddListener(() => { game.PlayButtonClick(); game.Resume(); });
            restart.onClick.AddListener(() => { game.PlayButtonClick(); game.Restart(); });
            settings.onClick.AddListener(ui.OpenSettings);
            menu.onClick.AddListener(() => { game.PlayButtonClick(); game.ShowMenu(); });
        }

        public void Refresh(GameManager game) { statistics.text = L10n.Tr("Счёт: ", "Score: ") + game.Score + L10n.Tr("   |   Длина: ", "   |   Length: ") + game.SnakeLength; }
    }
}
