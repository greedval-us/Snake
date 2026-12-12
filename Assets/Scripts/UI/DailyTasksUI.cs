using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class DailyTasksUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text resetTimer;
        [SerializeField] private TMP_Text[] titles;
        [SerializeField] private TMP_Text[] progress;
        [SerializeField] private Image[] fills;
        [SerializeField] private Button[] claims;
        [SerializeField] private Button back;
        private GameManager game;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Heading(transform, L10n.Tr("Ежедневные задания", "Daily tasks"), L10n.Tr("Небольшие цели — по 30 XP за каждую.", "Small goals worth 30 XP each."), font);
            resetTimer = UIFactory.Label("ResetTimer", transform, L10n.Tr("Новые задания через 00:00:00", "New tasks in 00:00:00"), .08f, .750f, .92f, .798f, 28, font, UIFactory.Muted, TextAlignmentOptions.Left);
            UIFactory.ScrollList("TaskList", transform, .075f, .157f, .925f, .738f, out var content);
            titles = new TMP_Text[3]; progress = new TMP_Text[3]; fills = new Image[3]; claims = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                var row = UIFactory.ListRow("Task_" + i, content, 300, sprite);
                titles[i] = UIFactory.Label("Title", row, "", .055f, .67f, .945f, .91f, 38, font, UIFactory.White, TextAlignmentOptions.Left);
                progress[i] = UIFactory.Label("Progress", row, "0 / 3   •   +30 XP", .055f, .43f, .945f, .64f, 30, font, UIFactory.Muted, TextAlignmentOptions.Left);
                var track = UIFactory.Panel("ProgressTrack", row, .06f, .365f, .94f, .385f, UIFactory.Background, sprite);
                fills[i] = UIFactory.Panel("Fill", track, 0, 0, 0, 1, UIFactory.Cyan, sprite).GetComponent<Image>();
                claims[i] = UIFactory.Button("Claim", row, L10n.Tr("Забрать", "Claim"), .055f, .055f, .945f, .305f, font, sprite, UIFactory.Cyan, 31, true);
            }
            back = UIFactory.Button("Back", transform, L10n.Tr("Назад", "Back"), .08f, .050f, .92f, .120f, font, sprite, UIFactory.PanelColor, 36);
        }

        public void Initialize(GameUI ui, GameManager manager)
        {
            game = manager;
            for (int i = 0; i < claims.Length; i++)
            {
                int task = i;
                claims[i].onClick.AddListener(() => { game.PlayButtonClick(); game.Progression.ClaimDailyTask(task); Refresh(game); });
            }
            back.onClick.AddListener(ui.CloseLocalScreen);
        }

        public void Refresh(GameManager manager)
        {
            resetTimer.text = L10n.Tr("Новые задания через ", "New tasks in ") + UIFactory.TimeLeft(manager.Progression.DailySecondsRemaining, true);
            for (int i = 0; i < claims.Length; i++)
            {
                var task = manager.Progression.GetDailyTask(i);
                titles[i].text = task.Title;
                progress[i].text = task.Progress + " / " + task.Goal + "   •   +" + task.RewardXp + " XP";
                fills[i].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(task.Progress / (float)Mathf.Max(1, task.Goal)), 1);
                bool ready = task.Progress >= task.Goal;
                claims[i].interactable = ready && !task.Claimed;
                claims[i].GetComponentInChildren<TMP_Text>().text = task.Claimed ? L10n.Tr("Получено", "Claimed") : ready ? L10n.Tr("Забрать", "Claim") : L10n.Tr("В процессе", "In progress");
            }
        }
    }
}
