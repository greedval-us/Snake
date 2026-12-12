using TMPro;
using UnityEngine;

namespace SnakeWords
{
    public sealed class GameOverUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text score;
        [SerializeField] private TMP_Text best;
        [SerializeField] private TMP_Text reason;
        [SerializeField] private TMP_Text statistics;
        [SerializeField] private UnityEngine.UI.Button restart;
        [SerializeField] private UnityEngine.UI.Button menu;
        [SerializeField] private UnityEngine.UI.Button revive;
        [SerializeField] private TMP_Text reviveStatus;
        [SerializeField] private GameObject editorRevive;
        [SerializeField] private UnityEngine.UI.Button editorReward;
        [SerializeField] private UnityEngine.UI.Button editorCancel;
        [SerializeField] private UnityEngine.UI.Button editorFailure;
        private bool initialized;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            var title = UIFactory.Label("Heading", transform, L10n.Tr("Игра окончена", "Game over"), .08f, .865f, .92f, .955f, 76, font, UIFactory.White);
            title.fontStyle = FontStyles.Bold;
            reason = UIFactory.Label("Reason", transform, L10n.Tr("Змейке стало тесно.", "The snake ran out of space."), .12f, .655f, .88f, .705f, 38, font, UIFactory.Muted);
            UIFactory.Label("ScoreLabel", transform, L10n.Tr("Ваш счёт", "Your score"), .1f, .592f, .9f, .637f, 38, font, UIFactory.Muted);
            score = UIFactory.Label("Score", transform, "0", .1f, .484f, .9f, .594f, 120, font, UIFactory.White);
            best = UIFactory.Label("Best", transform, L10n.Tr("Лучший счёт: 0", "Best score: 0"), .1f, .425f, .9f, .475f, 35, font, UIFactory.Cyan);
            statistics = UIFactory.Label("Statistics", transform, L10n.Tr("Слов: 0   |   Длина: 4", "Words: 0   |   Length: 4"), .1f, .37f, .9f, .42f, 38, font, UIFactory.Muted);
            restart = UIFactory.Button("Restart", transform, L10n.Tr("Начать заново", "Play again"), .1f, .162f, .9f, .234f, font, sprite, UIFactory.PanelColor, 37);
            menu = UIFactory.Button("MainMenu", transform, L10n.Tr("В меню", "Main menu"), .1f, .069f, .9f, .141f, font, sprite, UIFactory.PanelColor, 37);
            UIFactory.Label("Hint", transform, L10n.Tr("Каждая буква — новый шанс.", "Every letter is a fresh chance."), .1f, .014f, .9f, .05f, 25, font, UIFactory.Muted);
            BuildReviveControls(font, sprite);
            ApplyResultLayout();
        }

        private void BuildReviveControls(TMP_FontAsset font, Sprite sprite)
        {
            revive = UIFactory.Button("RewardedRevive", transform, L10n.Tr("Продолжить • видео", "Continue • video"), .1f, .278f, .9f, .354f, font, sprite, UIFactory.Cyan, 37, true);
            reviveStatus = UIFactory.Label("ReviveStatus", transform, L10n.Tr("Один раз за попытку", "Once per game"), .1f, .240f, .9f, .275f, 23, font, UIFactory.Muted);
            var choice = UIFactory.Card("EditorRevive", transform, .08f, .395f, .92f, .705f, sprite);
            editorRevive = choice.gameObject;
            UIFactory.Label("Heading", choice, L10n.Tr("Тест видео в редакторе", "Editor video test"), .06f, .78f, .94f, .96f, 31, font, UIFactory.White);
            editorReward = UIFactory.Button("Reward", choice, L10n.Tr("Подтвердить награду", "Confirm reward"), .07f, .53f, .93f, .75f, font, sprite, UIFactory.Cyan, 28, true);
            editorCancel = UIFactory.Button("Cancel", choice, L10n.Tr("Закрыть без награды", "Close without reward"), .07f, .28f, .93f, .50f, font, sprite, UIFactory.PanelColor, 27);
            editorFailure = UIFactory.Button("Failure", choice, L10n.Tr("Ошибка показа", "Playback error"), .07f, .03f, .93f, .25f, font, sprite, UIFactory.PanelColor, 27);
            editorRevive.SetActive(false);
        }

        public void Initialize(GameUI ui, GameManager game)
        {
            if (initialized) return;
            initialized = true;
            if (!revive) BuildReviveControls(score.font, restart.GetComponent<UnityEngine.UI.Image>().sprite);
            if (!menu)
            {
                var existing = transform.Find("MainMenu");
                menu = existing ? existing.GetComponent<UnityEngine.UI.Button>() :
                    UIFactory.Button("MainMenu", transform, L10n.Tr("На главную", "Home"), .1f, .155f, .9f, .235f,
                        score.font, restart.GetComponent<UnityEngine.UI.Image>().sprite, UIFactory.PanelColor, 37);
            }
            ApplyResultLayout();
            restart.onClick.AddListener(() => { game.PlayButtonClick(); game.Restart(); });
            menu.onClick.AddListener(() => { game.PlayButtonClick(); game.ShowMenu(); });
            revive.onClick.AddListener(() => { game.PlayButtonClick(); game.RequestRewardedRevive(); });
            editorReward.onClick.AddListener(() => game.ResolveEditorReviveTest(RewardedEnergyOutcome.Rewarded));
            editorCancel.onClick.AddListener(() => game.ResolveEditorReviveTest(RewardedEnergyOutcome.Cancelled));
            editorFailure.onClick.AddListener(() => game.ResolveEditorReviveTest(RewardedEnergyOutcome.Failed));
        }

        private void ApplyResultLayout()
        {
            var title = transform.Find("Heading").GetComponent<TMP_Text>();
            title.text = L10n.Tr("Игра окончена", "Game over");
            LocalizedCaption.Bind(title, title.text);
            title.alignment = reason.alignment = TextAlignmentOptions.Left;
            UIFactory.SetBounds(title.transform, .085f, .865f, .915f, .955f);
            UIFactory.SetFontRange(title, 48, 76);
            UIFactory.SetBounds(reason.transform, .085f, .772f, .915f, .86f);
            UIFactory.SetFontRange(reason, 33, 40);

            if (!transform.Find("ScoreCard"))
            {
                var card = UIFactory.Card("ScoreCard", transform, .08f, .453f, .92f, .747f, restart.image.sprite);
                card.SetAsFirstSibling();
            }
            UIFactory.SetBounds(transform.Find("ScoreLabel"), .105f, .682f, .895f, .732f);
            UIFactory.SetBounds(score.transform, .105f, .578f, .895f, .682f);
            score.fontStyle = FontStyles.Bold;
            UIFactory.SetBounds(best.transform, .105f, .524f, .895f, .576f);
            UIFactory.SetFontRange(best, 33, 41);
            UIFactory.SetBounds(statistics.transform, .105f, .467f, .895f, .522f);
            UIFactory.SetBounds(restart.transform, .08f, .331f, .92f, .414f);
            restart.GetComponent<UnityEngine.UI.Image>().color = UIFactory.Cyan;
            var retryCaption = restart.transform.Find("Caption").GetComponent<TMP_Text>();
            retryCaption.color = UIFactory.Background;
            retryCaption.fontStyle = FontStyles.Bold;
            UIFactory.SetBounds(menu.transform, .08f, .242f, .92f, .315f);
            menu.gameObject.SetActive(true);
            var menuCaption = menu.transform.Find("Caption").GetComponent<TMP_Text>();
            menuCaption.text = L10n.Tr("На главную", "Home");
            LocalizedCaption.Bind(menuCaption, menuCaption.text);
            UIFactory.SetBounds(revive.transform, .08f, .142f, .92f, .216f);
            revive.GetComponent<UnityEngine.UI.Image>().color = UIFactory.PanelColor;
            revive.transform.Find("Caption").GetComponent<TMP_Text>().color = UIFactory.White;
            UIFactory.SetBounds(reviveStatus.transform, .085f, .061f, .915f, .138f);
            UIFactory.SetFontRange(reviveStatus, 30, 37);
            var hint = transform.Find("Hint");
            if (hint) hint.gameObject.SetActive(false);
        }

        public void Refresh(GameManager game)
        {
            score.text = game.Score.ToString();
            best.text = L10n.Tr("Лучший счёт: ", "Best score: ") + game.Settings.highScore;
            reason.text = L10n.LocalizeExisting(game.StatusMessage);
            statistics.text = L10n.Tr("Слов: ", "Words: ") + game.WordsCompleted + L10n.Tr("   |   Длина: ", "   |   Length: ") + game.SnakeLength;
            bool monetization = game.RewardedRevivePlacementEnabled;
            bool available = !game.RewardedAdBusy && (game.InterstitialAds == null || !game.InterstitialAds.IsShowing);
            restart.interactable = menu.interactable = available;
            menu.gameObject.SetActive(true);
            var ads = game.RewardedRevive;
            revive.gameObject.SetActive(monetization && !game.AttemptAssisted);
            reviveStatus.gameObject.SetActive(monetization);
            editorRevive.SetActive(monetization && ads != null && ads.State == RewardedEnergyState.EditorChoice);
            if (!monetization) return;

            revive.interactable = available && game.CanRevive && ads != null && ads.CanRequest;
            reviveStatus.text = game.AttemptAssisted ? L10n.Tr("Продолжение уже использовано", "Continue already used") :
                ads == null || ads.State == RewardedEnergyState.Unavailable ? L10n.Tr("Видео пока недоступно. Можно начать заново.", "No video available. You can play again.") :
                ads.State == RewardedEnergyState.Ready ? L10n.Tr("Один раз за попытку • счёт и буквы сохранятся", "Once per game • keep your score and letters") : L10n.LocalizeExisting(ads.StatusMessage);
        }
    }
}
