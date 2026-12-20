using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class RecordsUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text best;
        [SerializeField] private TMP_Text length;
        [SerializeField] private TMP_Text words;
        [SerializeField] private TMP_Text games;
        [SerializeField] private Button back;
        [SerializeField] private TMP_Text classicBest;
        [SerializeField] private TMP_Text firstWordState, firstQuoteState, threeStarsState;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Heading(transform, L10n.Tr("Рекорды", "Records"), L10n.Tr("Твои результаты за всё время.", "Your all-time records."), font);
            best = Stat("HighScore", L10n.Tr("Лучший счёт", "Best score"), .09f, .59f, .91f, .785f, font, sprite, UIFactory.Cyan, 112);
            length = Stat("LongestSnake", L10n.Tr("Самая длинная змейка", "Longest snake"), .09f, .375f, .91f, .565f, font, sprite, UIFactory.Green, 101);
            words = Stat("Words", L10n.Tr("Собрано слов", "Words collected"), .09f, .16f, .487f, .35f, font, sprite, UIFactory.Purple, 91);
            games = Stat("Games", L10n.Tr("Сыграно партий", "Games played"), .513f, .16f, .91f, .35f, font, sprite, UIFactory.Cyan, 91);
            back = UIFactory.Button("Back", transform, L10n.Tr("<  В меню", "<  Main menu"), .13f, .052f, .87f, .115f, font, sprite, UIFactory.PanelColor, 37);
            EnsureLocalRecords();
            ApplyLayout();
        }

        private void EnsureLocalRecords()
        {
            // The existing serialized canvas contains the original four statistics.
            if (!classicBest)
                classicBest = Stat("ClassicBest", L10n.Tr("Рекорд классики", "Classic best"), .512f, .628f, .92f, .785f,
                    best.font, back.image.sprite, UIFactory.Cyan, 88);
            if (firstWordState) return;
            var card = UIFactory.Card("Achievements", transform, .08f, .145f, .92f, .354f, back.image.sprite);
            var title = UIFactory.Label("Heading", card, L10n.Tr("Достижения", "Achievements"),
                .05f, .738f, .95f, .965f, 40, best.font, UIFactory.White, TextAlignmentOptions.Left);
            title.fontStyle = FontStyles.Bold;
            firstWordState = Achievement(card, "FirstWord", L10n.Tr("Собрать первое слово", "Collect your first word"), .51f, .725f);
            firstQuoteState = Achievement(card, "FirstQuote", L10n.Tr("Завершить первую цитату", "Complete your first quote"), .278f, .493f);
            threeStarsState = Achievement(card, "ThreeStars", L10n.Tr("Получить 3 звезды за уровень", "Earn 3 stars on a level"), .046f, .261f);
        }

        private TMP_Text Achievement(Transform parent, string name, string goal, float bottom, float top)
        {
            var row = UIFactory.Rect(name, parent, .05f, bottom, .95f, top);
            UIFactory.Label("Goal", row, goal, 0, 0, .66f, 1, 36, best.font, UIFactory.White, TextAlignmentOptions.Left);
            return UIFactory.Label("State", row, string.Empty, .68f, 0, 1, 1, 32, best.font, UIFactory.Muted, TextAlignmentOptions.Right);
        }

        private TMP_Text Stat(string name, string title, float left, float bottom, float right, float top, TMP_FontAsset font, Sprite sprite, Color color, float size)
        {
            var panel = UIFactory.Card(name, transform, left, bottom, right, top, sprite);
            UIFactory.Label("Title", panel, title, .065f, .66f, .935f, .87f, 25, font, UIFactory.Muted);
            return UIFactory.Label("Value", panel, "0", .05f, .08f, .95f, .66f, size, font, color);
        }

        private void ApplyLayout()
        {
            var heading = transform.Find("Heading").GetComponent<TMP_Text>();
            var subtitle = transform.Find("Subtitle").GetComponent<TMP_Text>();
            UIFactory.SetBounds(heading.transform, .08f, .871f, .92f, .955f);
            UIFactory.SetFontRange(heading, 52, 68);
            UIFactory.SetBounds(subtitle.transform, .08f, .81f, .92f, .871f);
            UIFactory.SetFontRange(subtitle, 36, 44);

            UIFactory.SetBounds(best.transform.parent, .08f, .628f, .488f, .785f);
            best.transform.parent.GetComponent<Image>().color = UIFactory.SelectedPanelColor;
            ConfigureTile(best, .10f, 88);
            ConfigureTile(classicBest, .10f, 88);

            UIFactory.SetBounds(length.transform.parent, .08f, .532f, .92f, .611f);
            var lengthTitle = length.transform.parent.Find("Title").GetComponent<TMP_Text>();
            UIFactory.SetBounds(lengthTitle.transform, .055f, .10f, .68f, .90f);
            lengthTitle.alignment = TextAlignmentOptions.Left;
            UIFactory.SetFontRange(lengthTitle, 36, 48);
            UIFactory.SetBounds(length.transform, .70f, .10f, .945f, .90f);
            length.alignment = TextAlignmentOptions.Right;
            UIFactory.SetFontRange(length, 40, 78);

            UIFactory.SetBounds(words.transform.parent, .08f, .371f, .488f, .516f);
            UIFactory.SetBounds(games.transform.parent, .512f, .371f, .92f, .516f);
            ConfigureTile(words, .10f, 86);
            ConfigureTile(games, .10f, 86);
            UIFactory.SetBounds(back.transform, .08f, .038f, .92f, .116f);
            UIFactory.SetFontRange(back.transform.Find("Caption").GetComponent<TMP_Text>(), 37, 47);
        }

        private static void ConfigureTile(TMP_Text value, float inset, float maximumValueSize)
        {
            var title = value.transform.parent.Find("Title").GetComponent<TMP_Text>();
            UIFactory.SetBounds(title.transform, inset, .63f, 1f - inset, .92f);
            title.alignment = TextAlignmentOptions.Left;
            UIFactory.SetFontRange(title, 35, 47);
            UIFactory.SetBounds(value.transform, inset, .08f, 1f - inset, .61f);
            value.alignment = TextAlignmentOptions.Left;
            value.fontStyle = FontStyles.Bold;
            UIFactory.SetFontRange(value, 40, maximumValueSize);
        }

        private GameManager recordsGame;

        public void Initialize(GameUI ui)
        {
            EnsureLocalRecords();
            ApplyLayout();
            back.onClick.AddListener(ui.CloseLocalScreen);
#if UNITY_ANDROID
            transform.Find("Subtitle").gameObject.SetActive(false);
            var badges = UIFactory.Button("PlayAchievements", transform, L10n.Tr("Достижения", "Achievements"),
                .08f, .798f, .488f, .862f, best.font, back.image.sprite, UIFactory.PanelColor, 35);
            var boards = UIFactory.Button("PlayLeaderboards", transform, L10n.Tr("Лидеры", "Leaderboards"),
                .512f, .798f, .92f, .862f, best.font, back.image.sprite, UIFactory.PanelColor, 35);
            badges.onClick.AddListener(() => recordsGame?.SyncRecords(1));
            boards.onClick.AddListener(() => recordsGame?.SyncRecords(2));
#endif
        }

        public void Refresh(GameManager game)
        {
            recordsGame = game;
            game.SyncRecords();
            best.text = game.Settings.highScore.ToString();
            length.text = game.Settings.maxSnakeLength.ToString();
            words.text = game.Settings.wordsCompleted.ToString();
            games.text = game.Settings.gamesPlayed.ToString();
            classicBest.text = game.ClassicHighScore.ToString();
            ShowAchievementState(firstWordState, game.HasCompletedFirstWord);
            ShowAchievementState(firstQuoteState, game.HasCompletedFirstQuote);
            ShowAchievementState(threeStarsState, game.HasEarnedThreeStars);
        }

        private static void ShowAchievementState(TMP_Text label, bool earned)
        {
            label.text = earned ? L10n.Tr("Выполнено", "Completed") : L10n.Tr("В процессе", "In progress");
            label.color = earned ? UIFactory.Green : UIFactory.Muted;
        }
    }
}
