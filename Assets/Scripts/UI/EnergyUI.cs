using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class EnergyUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text stock;
        [SerializeField] private TMP_Text timer;
        [SerializeField] private TMP_Text explanation;
        [SerializeField] private Button rewarded;
        [SerializeField] private Button continueLevel;
        [SerializeField] private Button close;
        [SerializeField] private GameObject editorChoices;
        [SerializeField] private Button editorReward;
        [SerializeField] private Button editorCancel;
        [SerializeField] private Button editorError;
        private GameManager game;
        private GameUI ui;
        private int levelId = 1;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Card("Card", transform, .065f, .10f, .935f, .88f, sprite);
            heading = UIFactory.Label("Heading", transform, L10n.Tr("Энергия закончилась", "Out of energy"), .10f, .765f, .90f, .84f, 50, font, UIFactory.White);
            heading.fontStyle = FontStyles.Bold;
            stock = UIFactory.Label("Stock", transform, "0 / 10", .12f, .659f, .88f, .745f, 79, font, UIFactory.Cyan);
            timer = UIFactory.Label("Timer", transform, L10n.Tr("+1 через 20:00", "+1 in 20:00"), .12f, .598f, .88f, .65f, 34, font, UIFactory.Muted);
            explanation = UIFactory.Label("Explanation", transform, L10n.Tr("Энергия восстановится автоматически.", "Energy refills automatically."), .12f, .437f, .88f, .576f, 31, font, UIFactory.Muted);
            rewarded = UIFactory.Button("Rewarded", transform, L10n.Tr("Реклама пока недоступна", "Video unavailable"), .12f, .352f, .88f, .425f, font, sprite, UIFactory.Cyan, 34, true);
            var choices = UIFactory.Rect("EditorResultChoices", transform, .12f, .343f, .88f, .577f);
            editorChoices = choices.gameObject;
            UIFactory.Label("Label", choices, L10n.Tr("Тест в редакторе: выберите результат", "Editor test: choose an outcome"), 0, .77f, 1, 1, 29, font, UIFactory.Cyan);
            editorReward = UIFactory.Button("Reward", choices, L10n.Tr("Награда +5", "Reward +5"), 0, .43f, 1, .72f, font, sprite, UIFactory.Cyan, 31, true);
            editorCancel = UIFactory.Button("Cancel", choices, L10n.Tr("Закрыто", "Closed"), 0, .04f, .47f, .34f, font, sprite, UIFactory.Background, 29);
            editorError = UIFactory.Button("Error", choices, L10n.Tr("Ошибка", "Error"), .53f, .04f, 1, .34f, font, sprite, UIFactory.Background, 29);
            continueLevel = UIFactory.Button("Continue", transform, L10n.Tr("Начать уровень • 1 энергия", "Play level • 1 energy"), .12f, .248f, .88f, .322f, font, sprite, UIFactory.PanelColor, 32);
            close = UIFactory.Button("Close", transform, L10n.Tr("Назад", "Back"), .12f, .146f, .88f, .22f, font, sprite, UIFactory.Background, 34);
            editorChoices.SetActive(false);
        }

        public void Initialize(GameUI gameUI, GameManager manager)
        {
            ui = gameUI;
            game = manager;
            rewarded.onClick.AddListener(() => { game.PlayButtonClick(); game.RequestRewardedEnergy(); });
            editorReward.onClick.AddListener(() => game.ResolveEditorRewardedTest(RewardedEnergyOutcome.Rewarded));
            editorCancel.onClick.AddListener(() => game.ResolveEditorRewardedTest(RewardedEnergyOutcome.Cancelled));
            editorError.onClick.AddListener(() => game.ResolveEditorRewardedTest(RewardedEnergyOutcome.Failed));
            close.onClick.AddListener(ui.CloseEnergy);
            continueLevel.onClick.AddListener(() => { game.PlayButtonClick(); ui.CloseEnergy(); game.StartLevel(levelId); });
        }

        public void SetLevel(int id) { levelId = Mathf.Clamp(id, 1, ProgressionService.LevelCount); }

        public void Refresh(GameManager manager)
        {
            var progress = manager.Progression;
            bool full = progress.Energy >= ProgressionService.EnergyCap;
            heading.text = progress.Energy == 0 ? L10n.Tr("Энергия закончилась", "Out of energy") : L10n.Tr("Запас энергии", "Your energy");
            stock.text = progress.Energy + " / " + ProgressionService.EnergyCap;
            timer.text = full ? L10n.Tr("Запас восстановлен", "Energy refilled") : L10n.Tr("+1 через ", "+1 in ") + UIFactory.TimeLeft(progress.SecondsToNextEnergy);
            if (!manager.RewardedEnergyPlacementEnabled)
            {
                editorChoices.SetActive(false);
                rewarded.gameObject.SetActive(false);
                explanation.gameObject.SetActive(!full);
                explanation.text = L10n.Tr("Энергия восстановится автоматически.", "Energy refills automatically.");
                continueLevel.interactable = progress.Energy > 0;
                close.interactable = true;
                return;
            }

            var ads = manager.RewardedEnergy;
            bool choosing = ads.State == RewardedEnergyState.EditorChoice;
            bool busy = choosing || ads.State == RewardedEnergyState.Loading || ads.State == RewardedEnergyState.Showing;
            int addedEnergy = Mathf.Min(5, ProgressionService.EnergyCap - progress.Energy);
            editorChoices.SetActive(choosing);
            editorReward.GetComponentInChildren<TMP_Text>().text = L10n.Tr("Награда +", "Reward +") + addedEnergy;
            rewarded.gameObject.SetActive(!choosing);
            explanation.gameObject.SetActive(!choosing);
            continueLevel.interactable = progress.Energy > 0 && !busy;
            close.interactable = !busy || choosing;
            rewarded.interactable = manager.CanRequestRewardedEnergy && !full && !busy &&
                ads.State != RewardedEnergyState.Unavailable && progress.RewardedAdsRemaining > 0;
            string caption;
            if (full) caption = L10n.Tr("Запас энергии полон", "Energy is full");
            else if (ads.State == RewardedEnergyState.Loading) caption = L10n.Tr("Подготавливаем рекламу…", "Preparing video…");
            else if (ads.State == RewardedEnergyState.Showing) caption = L10n.Tr("Реклама открыта…", "Video is playing…");
            else if (progress.RewardedAdsRemaining <= 0) caption = L10n.Tr("На сегодня лимит исчерпан", "Daily limit reached");
            else if (ads.State == RewardedEnergyState.Unavailable) caption = L10n.Tr("Реклама пока недоступна", "Video unavailable");
            else caption = Application.isEditor ? L10n.Tr("Тестовая награда (редактор)", "Test reward (Editor)") : L10n.Tr("Смотреть рекламу • +", "Watch video • +") + addedEnergy + L10n.Tr(" энергии", " energy");
            rewarded.GetComponentInChildren<TMP_Text>().text = caption;
            string message = full ? L10n.Tr("Запас энергии полон. Можно начать уровень.", "Energy is full. Start a level!")
                : progress.RewardedAdsRemaining <= 0 ? L10n.Tr("Пополнения обновятся через ", "Refills reset in ") + UIFactory.TimeLeft(progress.DailySecondsRemaining, true) + "."
                : ads.State == RewardedEnergyState.Unavailable
                ? L10n.Tr("Сейчас нет рекламы. Энергия восстановится автоматически.", "No video is available. Energy refills automatically.")
                : ads.State == RewardedEnergyState.Rewarded ? L10n.Tr("Награда начислена. Можно продолжить игру.", "Reward added. Ready to play!")
                : ads.State == RewardedEnergyState.Cancelled ? L10n.Tr("Просмотр закрыт. Энергия не начислена.", "Video closed. No energy was added.")
                : ads.State == RewardedEnergyState.Failed ? L10n.Tr("Не удалось завершить просмотр. Попробуйте позже.", "The video could not finish. Try again later.")
                : Application.isEditor ? L10n.Tr("Тестовый режим редактора. Настоящая реклама не показывается.", "Editor test mode. No real ad is shown.")
                : L10n.Tr("Награда начисляется после полного просмотра.", "Finish the video to receive your reward.");
            explanation.text = message + L10n.Tr("\nДоступно пополнений сегодня: ", "\nRefills left today: ") + progress.RewardedAdsRemaining;
        }
    }
}
