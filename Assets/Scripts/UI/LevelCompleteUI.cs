using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class LevelCompleteUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text stars;
        [SerializeField] private TMP_Text reward;
        [SerializeField] private TMP_Text result;
        [SerializeField] private TMP_Text quote;
        [SerializeField] private Button next;
        [SerializeField] private Button replay;
        [SerializeField] private Button map;
        [SerializeField] private Button pass;
        [SerializeField] private Button mainMenu;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            heading = UIFactory.Label("Heading", transform, L10n.Tr("Уровень пройден", "Level complete"), .08f, .745f, .92f, .838f, 66, font, UIFactory.White);
            heading.fontStyle = FontStyles.Bold;
            stars = UIFactory.Label("Stars", transform, L10n.Tr("Звёзды: 3 / 3", "Stars: 3 / 3"), .1f, .653f, .9f, .731f, 51, font, UIFactory.Cyan);
            reward = UIFactory.Label("Reward", transform, "+100 XP", .1f, .565f, .9f, .641f, 60, font, UIFactory.Green);
            result = UIFactory.Label("Result", transform, "", .1f, .458f, .9f, .562f, 40, font, UIFactory.Muted);
            quote = UIFactory.Label("Quote", transform, "", .08f, .772f, .92f, .955f, 46, font, UIFactory.White);
            next = ActionButton("NextLevel", L10n.Tr("Следующий уровень • 1 энергия", "Next level • 1 energy"), font, sprite, UIFactory.Cyan, true);
            replay = ActionButton("Replay", L10n.Tr("Повторить • 1 энергия", "Replay • 1 energy"), font, sprite, UIFactory.PanelColor);
            map = ActionButton("Campaign", L10n.Tr("Карта уровней", "Level map"), font, sprite, UIFactory.PanelColor);
            pass = ActionButton("BattlePass", L10n.Tr("Открыть пропуск", "Open season pass"), font, sprite, UIFactory.PanelColor);
            ConfigureResultActions();
        }

        private Button ActionButton(string name, string caption, TMP_FontAsset font, Sprite sprite, Color color, bool primary = false)
        {
            return UIFactory.Button(name, transform, caption, .10f, 0, .90f, 1, font, sprite, color, primary ? 36 : 34, primary);
        }

        private void ConfigureResultActions()
        {
            if (!mainMenu)
                mainMenu = ActionButton("MainMenu", L10n.Tr("В главное меню", "Back to main menu"), heading.font, next.image.sprite, UIFactory.SelectedPanelColor);
            if (!transform.Find("QuoteCard"))
            {
                var card = UIFactory.Card("QuoteCard", transform, .08f, .646f, .92f, .84f, next.image.sprite);
                card.SetAsFirstSibling();
            }
            UIFactory.SetBounds(heading.transform, .085f, .85f, .915f, .949f);
            heading.alignment = TextAlignmentOptions.Left;
            UIFactory.SetFontRange(heading, 40, 64);
            UIFactory.SetBounds(quote.transform, .115f, .664f, .885f, .822f);
            UIFactory.SetFontRange(quote, 34, 51);
            UIFactory.SetBounds(stars.transform, .085f, .558f, .525f, .627f);
            UIFactory.SetFontRange(stars, 33, 45);
            stars.alignment = TextAlignmentOptions.Left;
            stars.color = UIFactory.Gold;
            UIFactory.SetBounds(reward.transform, .535f, .558f, .915f, .627f);
            UIFactory.SetFontRange(reward, 33, 48);
            reward.alignment = TextAlignmentOptions.Right;
            UIFactory.SetBounds(result.transform, .085f, .431f, .915f, .554f);
            UIFactory.SetFontRange(result, 31, 40);
            result.alignment = TextAlignmentOptions.Left;
            ArrangeActions(false);
        }

        private void ArrangeActions(bool lastLevel)
        {
            next.gameObject.SetActive(!lastLevel);
            UIFactory.SetBounds(next.transform, .08f, .330f, .92f, .414f);
            float lift = lastLevel ? .094f : 0f;
            UIFactory.SetBounds(mainMenu.transform, .08f, lastLevel ? .330f : .244f, .92f, lastLevel ? .414f : .32f);
            mainMenu.image.color = lastLevel ? UIFactory.Cyan : UIFactory.SelectedPanelColor;
            var caption = mainMenu.transform.Find("Caption").GetComponent<TMP_Text>();
            caption.color = lastLevel ? UIFactory.Background : UIFactory.White;
            caption.fontStyle = lastLevel ? FontStyles.Bold : FontStyles.Normal;
            UIFactory.SetBounds(replay.transform, .08f, .155f + lift, .92f, .229f + lift);
            UIFactory.SetBounds(map.transform, .08f, .060f + lift, .49f, .134f + lift);
            UIFactory.SetBounds(pass.transform, .51f, .060f + lift, .92f, .134f + lift);
        }

        public void Initialize(GameUI ui, GameManager game)
        {
            ConfigureResultActions();
            next.onClick.AddListener(() => { game.PlayButtonClick(); if (game.CampaignLevel < ProgressionService.LevelCount) game.StartLevel(game.CampaignLevel + 1); });
            mainMenu.onClick.AddListener(() => { game.PlayButtonClick(); game.ShowMenu(); });
            replay.onClick.AddListener(() => { game.PlayButtonClick(); game.StartLevel(game.CampaignLevel); });
            map.onClick.AddListener(ui.OpenCampaign);
            pass.onClick.AddListener(ui.OpenBattlePass);
        }

        public void Refresh(GameManager game)
        {
            bool finished = game.CampaignLevel >= ProgressionService.LevelCount;
            heading.text = finished ? L10n.Tr("Кампания пройдена", "Campaign complete") : L10n.Tr("Уровень ", "Level ") + game.CampaignLevel + L10n.Tr(" пройден", " complete");
            quote.text = "«" + game.CampaignDefinition.QuoteText + "»\n<size=80%>" + game.CampaignDefinition.QuoteAuthor + "</size>";
            stars.text = L10n.Tr("Звёзды: ", "Stars: ") + game.LastLevelStars + " / 3";
            reward.text = game.LastLevelXp > 0 ? "+" + game.LastLevelXp + " XP" : L10n.Tr("XP не начислен", "No XP added");
            result.text = L10n.Tr("Слов собрано: ", "Words collected: ") + game.WordsCompleted + L10n.Tr("\nСчёт: ", "\nScore: ") + game.Score + L10n.Tr("   •   Прогресс сохранён", "   •   Progress saved");
            if (game.AttemptAssisted) result.text += L10n.Tr("\nС продолжением • не более 2 звёзд", "\nUsed continue • up to 2 stars");
            if (next.gameObject.activeSelf == finished) ArrangeActions(finished);
            bool available = game.InterstitialAds == null || !game.InterstitialAds.IsShowing;
            next.interactable = mainMenu.interactable = replay.interactable = map.interactable = pass.interactable = available;
        }
    }
}
