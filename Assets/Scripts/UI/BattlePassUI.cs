using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class BattlePassUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text progressLabel;
        [SerializeField] private TMP_Text seasonLabel;
        [SerializeField] private TMP_Text badgeLabel;
        [SerializeField] private TMP_Text feedbackLabel;
        [SerializeField] private Image fill;
        [SerializeField] private Button[] claims;
        [SerializeField] private TMP_Text[] rewards;
        [SerializeField] private TMP_Text[] tierTitles;
        [SerializeField] private Button back;
        [SerializeField] private ScrollRect rewardScroll;
        private GameManager game;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Heading(transform, L10n.Tr("Бесплатный пропуск", "Free season pass"), L10n.Tr("Играй, получай XP и забирай награды.", "Play, earn XP and claim rewards."), font);
            progressLabel = UIFactory.Label("Progress", transform, "0 / 200 XP", .08f, .758f, .92f, .800f, 32, font, UIFactory.White, TextAlignmentOptions.Left);
            var track = UIFactory.Panel("ProgressTrack", transform, .08f, .735f, .92f, .747f, UIFactory.PanelColor, sprite);
            fill = UIFactory.Panel("Fill", track, 0, 0, 0, 1, UIFactory.Cyan, sprite).GetComponent<Image>();
            seasonLabel = UIFactory.Label("Season", transform, L10n.Tr("Сезон: 30 дней", "Season: 30 days"), .08f, .692f, .92f, .731f, 27, font, UIFactory.Muted, TextAlignmentOptions.Left);
            badgeLabel = UIFactory.Label("Badge", transform, L10n.Tr("Титул: Начинающий", "Title: Beginner"), .08f, .647f, .92f, .690f, 27, font, UIFactory.Cyan, TextAlignmentOptions.Left);
            rewardScroll = UIFactory.ScrollList("RewardList", transform, .075f, .185f, .925f, .638f, out var content);
            claims = new Button[ProgressionService.PassTiers];
            rewards = new TMP_Text[claims.Length];
            tierTitles = new TMP_Text[claims.Length];
            for (int i = 0; i < claims.Length; i++)
            {
                var row = UIFactory.ListRow("Tier_" + (i + 1).ToString("00"), content, 164, sprite);
                tierTitles[i] = UIFactory.Label("Tier", row, L10n.Tr("Ступень ", "Tier ") + (i + 1) + " • " + ((i + 1) * ProgressionService.PassXpPerTier) + " XP", .05f, .59f, .61f, .90f, 27, font, UIFactory.Muted, TextAlignmentOptions.Left);
                rewards[i] = UIFactory.Label("Reward", row, "", .05f, .17f, .61f, .57f, 32, font, UIFactory.White, TextAlignmentOptions.Left);
                claims[i] = UIFactory.Button("Claim", row, L10n.Tr("Забрать", "Claim"), .65f, .16f, .95f, .83f, font, sprite, UIFactory.Cyan, 28, true);
            }
            feedbackLabel = UIFactory.Label("Feedback", transform, "", .08f, .128f, .92f, .176f, 27, font, UIFactory.Muted);
            back = UIFactory.Button("Back", transform, L10n.Tr("Назад", "Back"), .08f, .041f, .92f, .109f, font, sprite, UIFactory.PanelColor, 36);
        }

        public void Initialize(GameUI ui, GameManager manager)
        {
            game = manager;
            for (int i = 0; i < claims.Length; i++)
            {
                int tier = i + 1;
                claims[i].onClick.AddListener(() =>
                {
                    game.PlayButtonClick();
                    bool claimed = game.Progression.ClaimPassReward(tier);
                    feedbackLabel.text = claimed ? L10n.Tr("Награда получена", "Reward claimed") : L10n.Tr("Для энергии нужны два свободных места.", "Make room for 2 energy first.");
                    Refresh(game);
                });
            }
            back.onClick.AddListener(ui.CloseLocalScreen);
        }

        public void Refresh(GameManager manager)
        {
            var progress = manager.Progression;
            int finished = Mathf.Min(ProgressionService.PassTiers, progress.SeasonXp / ProgressionService.PassXpPerTier);
            int target = ProgressionService.PassTiers * ProgressionService.PassXpPerTier;
            progressLabel.text = L10n.Tr("Ступени ", "Tiers ") + finished + " / 20   •   " + progress.SeasonXp + " / " + target + " XP";
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress.SeasonXp / (float)(ProgressionService.PassTiers * ProgressionService.PassXpPerTier)), 1);
            int days = Mathf.Max(0, Mathf.CeilToInt(progress.SeasonSecondsRemaining / 86400f));
            seasonLabel.text = L10n.Tr("До нового сезона: ", "Next season in: ") + days + L10n.Tr(" дн.   •   Все награды бесплатны", " days   •   All rewards are free");
            badgeLabel.text = L10n.Tr("Титул: ", "Title: ") + progress.BadgeTitle;
            bool needsEnergyRoom = false;
            for (int i = 0; i < claims.Length; i++)
            {
                int tier = i + 1;
                tierTitles[i].text = L10n.Tr("Ступень ", "Tier ") + tier + " • " + (tier * ProgressionService.PassXpPerTier) + " XP";
                bool claimed = progress.IsPassClaimed(tier);
                bool unlocked = progress.IsPassUnlocked(tier);
                bool room = tier % 5 == 0 || progress.Energy <= ProgressionService.EnergyCap - 2;
                rewards[i].text = progress.PassRewardLabel(tier);
                claims[i].interactable = unlocked && !claimed && room;
                if (unlocked && !claimed && !room) needsEnergyRoom = true;
                claims[i].GetComponentInChildren<TMP_Text>().text = claimed ? L10n.Tr("Получено", "Claimed") : unlocked ? (room ? L10n.Tr("Забрать", "Claim") : L10n.Tr("Нет места", "No room")) : L10n.Tr("Ещё ", "Need ") + Mathf.Max(0, tier * ProgressionService.PassXpPerTier - progress.SeasonXp) + " XP";
            }
            string roomMessage = L10n.Tr("Для +2 энергии нужны два свободных места.", "Make room for +2 energy first.");
            if (needsEnergyRoom) feedbackLabel.text = roomMessage;
            else if (feedbackLabel.text == roomMessage) feedbackLabel.text = string.Empty;
            else feedbackLabel.text = L10n.LocalizeExisting(feedbackLabel.text);
        }

        private void OnEnable()
        {
            if (!Application.isPlaying || !rewardScroll || game == null) return;
            int tier = 1;
            while (tier < ProgressionService.PassTiers && game.Progression.IsPassClaimed(tier)) tier++;
            if (!game.Progression.IsPassUnlocked(tier))
                tier = Mathf.Clamp(game.Progression.SeasonXp / ProgressionService.PassXpPerTier + 1, 1, ProgressionService.PassTiers);
            StartCoroutine(UIFactory.RevealRow(rewardScroll, tier - 1, 164));
        }
    }
}
