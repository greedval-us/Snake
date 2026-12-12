using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class TutorialUI : MonoBehaviour
    {
        [SerializeField] private Button done;
        [SerializeField] private TMP_Text actionCaption;
        private GameManager game;
        private TMP_Text steeringTitle;
        private TMP_Text steeringHint;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Heading(transform, L10n.Tr("Как играть", "How to play"), L10n.Tr("Собирай слово по одной букве.", "Build each word one letter at a time."), font);
            done = UIFactory.Button("Done", transform, L10n.Tr("Начать игру", "Start playing"), .08f, .035f, .92f, .111f, font, sprite, UIFactory.Cyan, 42, true);
            actionCaption = done.GetComponentInChildren<TMP_Text>();
            ApplyLayout();
        }

        public void Initialize(GameUI ui, GameManager manager)
        {
            game = manager;
            ApplyLayout();
            done.onClick.AddListener(ui.CompleteTutorial);
        }

        private void ApplyLayout()
        {
            UIFactory.PolishScreenHeader(transform);
            UIFactory.SetBounds((RectTransform)done.transform, .08f, .035f, .92f, .111f);

            var steering = Rule(1, L10n.Tr("Начни со стрелки", "Start with an arrow"),
                L10n.Tr("Нажми стрелку, чтобы повернуть. Удерживай её для ускорения.", "Press an arrow to turn. Hold it to speed up."));
            steeringTitle = steering.Find("Title").GetComponent<TMP_Text>();
            steeringHint = steering.Find("Description").GetComponent<TMP_Text>();
            Rule(2, L10n.Tr("Собирай буквы по порядку", "Collect letters in order"),
                L10n.Tr("Для «КОТ» собери К, О, Т. В кампании и на лёгкой сложности нужная буква подсвечена.", "For CAT, collect C, A, then T. In the campaign and on Easy, the next letter glows."));
            Rule(3, L10n.Tr("Верная буква удлиняет змейку", "Correct letters grow your snake"),
                L10n.Tr("Верная буква даёт 10 очков. За слова без ошибок растёт бонус.", "Each correct letter earns 10 points. Complete words without mistakes to grow your bonus."));
            Rule(4, L10n.Tr("Обходи хвост и блоки", "Avoid your tail and blocks"),
                L10n.Tr("Удар о тело или блок завершает игру. В режиме «Переход» края поля соединены.", "Hitting your body or a block ends the run. With Wrap on, opposite edges connect."));
            Rule(5, L10n.Tr("Переходи к следующему слову", "Continue to the next word"),
                L10n.Tr("Нажми «Дальше» и выбери направление. В кампании из слов складывается цитата.", "Tap Next, then choose a direction. In the campaign, the words form a quote."));

            var legacyRule = transform.Find("Rule6");
            if (legacyRule) legacyRule.gameObject.SetActive(false);
        }

        private RectTransform Rule(int number, string title, string description)
        {
            string name = "Rule" + number;
            var card = transform.Find(name) as RectTransform;
            if (!card)
            {
                card = UIFactory.Card(name, transform, 0, 0, 1, 1, done.image.sprite);
                UIFactory.Label("Number", card, number.ToString(), 0, 0, 1, 1, 48, actionCaption.font, UIFactory.Cyan);
                UIFactory.Label("Title", card, title, 0, 0, 1, 1, 40, actionCaption.font, UIFactory.White);
                UIFactory.Label("Description", card, description, 0, 0, 1, 1, 36, actionCaption.font, UIFactory.Muted);
            }
            float top = .805f - (number - 1) * .136f;
            UIFactory.SetBounds(card, .08f, top - .124f, .92f, top);
            var index = card.Find("Number").GetComponent<TMP_Text>();
            index.color = UIFactory.Cyan;
            UIFactory.SetBounds(index.rectTransform, .02f, .18f, .12f, .82f);
            SetText(card, "Title", title, .53f, .94f, 33, 41).fontStyle = FontStyles.Bold;
            SetText(card, "Description", description, .035f, .55f, 30, 36);
            return card;
        }

        private static TMP_Text SetText(RectTransform card, string childName, string value, float bottom, float top, float min, float max)
        {
            var label = card.Find(childName).GetComponent<TMP_Text>();
            UIFactory.SetBounds(label.rectTransform, .135f, bottom, .97f, top);
            UIFactory.SetFontRange(label, min, max);
            label.alignment = TextAlignmentOptions.Left;
            label.text = value;
            LocalizedCaption.Bind(label, value);
            return label;
        }

        public void Refresh(bool firstRun)
        {
            actionCaption.text = firstRun ? L10n.Tr("Начать игру", "Start playing") : L10n.Tr("Понятно", "Got it");
            bool arrows = game.Settings.controlType == 1;
            steeringTitle.text = arrows ? L10n.Tr("Начни со стрелки", "Start with an arrow") : L10n.Tr("Начни со свайпа", "Start with a swipe");
            steeringHint.text = arrows
                ? L10n.Tr("Нажми стрелку, чтобы повернуть. Удерживай её для ускорения.", "Press an arrow to turn. Hold it to speed up.")
                : L10n.Tr("Проведи пальцем в сторону хода. Держи палец на поле для ускорения.", "Swipe in the direction you want to move. Keep a finger on the board to speed up.");
        }
    }
}
