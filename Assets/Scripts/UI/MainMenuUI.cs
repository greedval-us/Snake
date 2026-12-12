using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Button play;
        [SerializeField] private Button settings;
        [SerializeField] private Button records;
        [SerializeField] private Button tutorial;
        [SerializeField] private Button shop;
        [SerializeField] private TMP_Text best;
        [SerializeField] private Button campaign;
        [SerializeField] private TMP_Text nextLevel;
        [SerializeField] private TMP_Text nextGoal;
        [SerializeField] private Image snakeIllustration;
        [SerializeField] private GameObject fallbackIllustration;
        [SerializeField] private Sprite defaultIllustration;
        [SerializeField] private TMP_Text[] fallbackLetters;
        private CosmeticService cosmeticService;
        private bool initialized;
        private bool layoutApplied;

        private const float DockAnchor = .06f;
        private const float HeaderAnchor = .958f;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            var art = UIFactory.Art;
            defaultIllustration = art ? art.Hero : null;
            var classicArt = CosmeticArt.Load(CosmeticCatalog.Classic.Id);
            var preview = classicArt && classicArt.Preview ? classicArt.Preview : defaultIllustration;
            if (preview)
                snakeIllustration = UIFactory.Artwork("SnakeIllustration", transform, preview, .15f, .565f, .85f, .80f, Color.white);
            else BuildSnakeIllustration(font, sprite);
            if (snakeIllustration)
            {
                snakeIllustration.gameObject.AddComponent<Shadow>();
            }
            ApplyLayout(font, sprite);
        }

        private void ApplyLayout(TMP_FontAsset font, Sprite sprite)
        {
            if (layoutApplied) return;
            layoutApplied = true;
            // Upgrade scene-authored menus in place as well as freshly generated layouts.
            string[] hidden = { "Energy", "EnergyTimer", "NextLevelCard", "BattlePass", "DailyTasks", "Modes" };
            foreach (string name in hidden)
            {
                var legacy = transform.Find(name);
                if (legacy) legacy.gameObject.SetActive(false);
            }
            var title = PlaceLabel("Title", L10n.Tr("Змейка слов", "Word Snake"), 77, font, UIFactory.White);
            SetBand(title.transform, .08f, .75f, HeaderAnchor, -88, 0);
            title.alignment = TextAlignmentOptions.Left;
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = -1f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            best = PlaceLabel("Best", L10n.Tr("Лучший счёт: 0", "Best score: 0"), 39, font, UIFactory.Muted);
            SetBand(best.transform, .08f, .75f, HeaderAnchor, -143, -89);
            best.alignment = TextAlignmentOptions.Left;

            // Keep the cosmetic preview floating in open space, clear of the main action.
            var illustration = transform.Find("SnakeIllustration");
            if (illustration)
            {
                var shadow = illustration.GetComponent<Shadow>();
                if (shadow)
                {
                    shadow.effectColor = new Color(0, 0, 0, .24f);
                    shadow.effectDistance = new Vector2(0, -6);
                }
                var motion = illustration.GetComponent<UIScreenMotion>();
                if (motion) motion.enabled = false;
            }
            PlaceIllustration(illustration);
            PlaceIllustration(transform.Find("SelectedStyleIllustration"));

            settings = MenuButton(settings, "Settings", L10n.Tr("Настройки", "Settings"), 32, font, sprite);
            UIFactory.SetSizeAtAnchor((RectTransform)settings.transform, new Vector2(.92f, HeaderAnchor),
                new Vector2(120, 120), new Vector2(-60, -60));
            AddIcon(settings, font, sprite, true);

            var hint = PlaceLabel("ClassicHint", L10n.Tr("Собирай буквы по порядку", "Collect the letters in order"),
                38, font, UIFactory.Muted);
            SetBand(hint.transform, .08f, .92f, DockAnchor, 588, 658);
            play = MenuButton(play, "Play", L10n.Tr("Играть", "Play"), 56, font, sprite, true);
            SetBand(play.transform, .08f, .92f, DockAnchor, 416, 566);
            campaign = MenuButton(campaign, "Campaign", L10n.Tr("Кампания цитат", "Quote campaign"), 46, font, sprite);
            SetBand(campaign.transform, .08f, .92f, DockAnchor, 190, 386);
            var campaignCaption = campaign.transform.Find("Caption").GetComponent<TMP_Text>();
            SetBounds(campaignCaption.transform, .05f, .46f, .85f, .90f);
            campaignCaption.alignment = TextAlignmentOptions.Left;
            campaignCaption.fontStyle = FontStyles.Bold;
            var arrow = campaign.transform.Find("Open")?.GetComponent<TMP_Text>();
            if (!arrow) arrow = UIFactory.Label("Open", campaign.transform, "→", .86f, .46f, .95f, .90f, 49, font, UIFactory.Cyan, TextAlignmentOptions.Right);
            nextLevel = PlaceLabel("NextLevel", L10n.Tr("Уровень 1", "Level 1"), 36, font, UIFactory.Muted);
            SetBand(nextLevel.transform, .122f, .62f, DockAnchor, 212, 274);
            nextLevel.alignment = TextAlignmentOptions.Left;
            nextGoal = PlaceLabel("NextGoal", string.Empty, 36, font, UIFactory.Muted);
            SetBand(nextGoal.transform, .64f, .878f, DockAnchor, 212, 274);
            nextGoal.alignment = TextAlignmentOptions.Right;
            // These serialized labels retain their paths and pass taps through to the campaign card.
            nextLevel.transform.SetAsLastSibling();
            nextGoal.transform.SetAsLastSibling();

            records = MenuButton(records, "Records", L10n.Tr("Рекорды", "Records"), 36, font, sprite);
            tutorial = MenuButton(tutorial, "Tutorial", L10n.Tr("Как играть", "How to play"), 36, font, sprite);
            shop = MenuButton(shop, "Shop", L10n.Tr("Магазин", "Shop"), 36, font, sprite);
            SetBand(records.transform, .08f, .344f, DockAnchor, 0, 148);
            SetBand(tutorial.transform, .368f, .632f, DockAnchor, 0, 148);
            SetBand(shop.transform, .656f, .92f, DockAnchor, 0, 148);
            AddIcon(records, font, sprite);
            AddIcon(tutorial, font, sprite);
            AddIcon(shop, font, sprite);

            var divider = transform.Find("MenuAccents/UtilityDivider");
            if (divider) divider.gameObject.SetActive(false);
        }

        private TMP_Text PlaceLabel(string name, string value, float size, TMP_FontAsset font, Color color)
        {
            var label = transform.Find(name)?.GetComponent<TMP_Text>();
            if (!label) label = UIFactory.Label(name, transform, value, 0, 0, 1, 1, size, font, color);
            StyleLabel(label, size, color);
            return label;
        }

        private static void SetBand(Transform target, float left, float right, float anchor, float bottom, float top)
        {
            var rect = (RectTransform)target;
            rect.anchorMin = new Vector2(left, anchor);
            rect.anchorMax = new Vector2(right, anchor);
            rect.offsetMin = new Vector2(0, bottom);
            rect.offsetMax = new Vector2(0, top);
        }

        private static void PlaceIllustration(Transform target)
        {
            if (!(target is RectTransform rect)) return;
            rect.anchorMin = new Vector2(.12f, DockAnchor);
            rect.anchorMax = new Vector2(.88f, HeaderAnchor);
            rect.offsetMin = new Vector2(0, 676);
            rect.offsetMax = new Vector2(0, -166);
        }

        private static void StyleLabel(TMP_Text label, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            if (!label) return;
            label.color = color;
            label.alignment = alignment;
            UIFactory.SetFontRange(label, size * .82f, size);
            label.raycastTarget = false;
        }

        private Button MenuButton(Button button, string name, string value, float size, TMP_FontAsset font, Sprite sprite, bool primary = false)
        {
            var face = primary ? UIFactory.Cyan : UIFactory.PanelColor;
            if (!button) button = UIFactory.Button(name, transform, value, 0, 0, 1, 1, font, sprite, face, size, primary);
            else SetCaption(button, value);
            var image = button.GetComponent<Image>();
            if (image)
            {
                image.color = face;
                image.raycastTarget = true;
                UIShadedSurface.Apply(image, primary ? .10f : .05f);
            }
            var caption = button.transform.Find("Caption").GetComponent<TMP_Text>();
            StyleLabel(caption, size, primary ? UIFactory.Background : UIFactory.White);
            caption.fontStyle = primary ? FontStyles.Bold : FontStyles.Normal;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            var rim = button.transform.Find("TopRim");
            if (rim) rim.gameObject.SetActive(false);
            var shadow = button.GetComponent<Shadow>();
            if (shadow)
            {
                shadow.effectColor = new Color(0, 0, 0, primary ? .30f : .16f);
                shadow.enabled = primary;
            }
            return button;
        }

        private static void SetBounds(Transform target, float left, float bottom, float right, float top)
        {
            if (!(target is RectTransform rect)) return;
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void SetCaption(Button button, string value)
        {
            var caption = button.transform.Find("Caption").GetComponent<TMP_Text>();
            caption.text = value;
            LocalizedCaption.Bind(caption, value);
        }

        private static void AddIcon(Button button, TMP_FontAsset font, Sprite sprite, bool iconOnly = false)
        {
            var caption = button.transform.Find("Caption").GetComponent<TMP_Text>();
            caption.gameObject.SetActive(!iconOnly);
            if (!iconOnly) SetBounds(caption.transform, .035f, .075f, .965f, .475f);
            var icon = button.transform.Find("Icon") as RectTransform;
            if (!icon) icon = UIFactory.Rect("Icon", button.transform, 0, 0, 1, 1);
            UIFactory.SetSizeAtAnchor(icon, new Vector2(.5f, iconOnly ? .5f : .69f), Vector2.one * (iconOnly ? 60 : 54));
            if (icon.childCount != 0) return;
            string name = button.name;
            if (name == "Tutorial")
            {
                var question = UIFactory.Label("Question", icon, "?", 0, 0, 1, 1, 52, font, UIFactory.Cyan);
                question.fontStyle = FontStyles.Bold;
                question.margin = Vector4.zero;
            }
            else if (name == "Records")
            {
                UIFactory.Panel("Left", icon, .04f, .06f, .28f, .52f, UIFactory.Cyan, sprite);
                UIFactory.Panel("Middle", icon, .38f, .06f, .62f, .90f, UIFactory.Cyan, sprite);
                UIFactory.Panel("Right", icon, .72f, .06f, .96f, .37f, UIFactory.Cyan, sprite);
            }
            else if (name == "Shop")
            {
                UIFactory.Panel("Bag", icon, .10f, .04f, .90f, .72f, UIFactory.Cyan, sprite);
                UIFactory.Panel("HandleTop", icon, .30f, .84f, .70f, .96f, UIFactory.Cyan, sprite);
                UIFactory.Panel("HandleLeft", icon, .30f, .63f, .41f, .91f, UIFactory.Cyan, sprite);
                UIFactory.Panel("HandleRight", icon, .59f, .63f, .70f, .91f, UIFactory.Cyan, sprite);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    float y = .18f + i * .30f;
                    UIFactory.Panel("Track" + i, icon, .02f, y, .98f, y + .055f, UIFactory.White, sprite);
                    float x = i == 1 ? .62f : .22f;
                    UIFactory.Panel("Knob" + i, icon, x, y - .10f, x + .17f, y + .15f, UIFactory.Cyan, sprite);
                }
            }
        }

        private void BuildSnakeIllustration(TMP_FontAsset font, Sprite sprite)
        {
            var hero = UIFactory.Rect("SnakeIllustration", transform, .15f, .682f, .85f, .818f);
            fallbackIllustration = hero.gameObject;
            string letters = L10n.Tr("СЛОВО", "WORDS");
            fallbackLetters = new TMP_Text[letters.Length];
            for (int i = 0; i < letters.Length; i++)
            {
                float x = .11f + i * .157f;
                var card = UIFactory.Panel("Letter" + i, hero, x, .67f, x + .12f, .955f,
                    i == 0 ? new Color(.19f, .25f, .23f, 1) : UIFactory.PanelColor, sprite);
                fallbackLetters[i] = UIFactory.Label("Letter", card, letters[i].ToString(), 0, 0, 1, 1, 45, font, i == 0 ? UIFactory.Cyan : UIFactory.White);
            }
            UIFactory.Panel("Body", hero, .085f, .235f, .80f, .455f, UIFactory.Green, sprite);
            var head = UIFactory.Panel("Head", hero, .715f, .19f, .885f, .505f, UIFactory.Green, sprite);
            UIFactory.Panel("EyeTop", head, .65f, .60f, .79f, .73f, UIFactory.Background, sprite);
            UIFactory.Panel("EyeBottom", head, .65f, .27f, .79f, .40f, UIFactory.Background, sprite);
        }

        public void Initialize(GameUI ui, GameManager game)
        {
            if (initialized) return;
            initialized = true;
            ApplyLayout(best.font, play.GetComponent<Image>().sprite);
            SetCaption(shop, game.MonetizationEnabled ? L10n.Tr("Магазин", "Shop") : L10n.Tr("Облики", "Styles"));
            // Also support a scene saved before the illustration fields were introduced.
            if (!snakeIllustration)
            {
                var existing = transform.Find("SnakeIllustration");
                if (existing)
                {
                    snakeIllustration = existing.GetComponent<Image>();
                    if (!snakeIllustration) fallbackIllustration = existing.gameObject;
                }
            }
            if (!defaultIllustration)
            {
                var art = UIFactory.Art;
                if (art) defaultIllustration = art.Hero;
            }
            if (cosmeticService != null) cosmeticService.Changed -= RefreshIllustration;
            cosmeticService = game.Cosmetics;
            if (cosmeticService != null) cosmeticService.Changed += RefreshIllustration;
            RefreshIllustration();
            play.onClick.AddListener(() => { game.PlayButtonClick(); game.StartGame(GameMode.Classic); });
            settings.onClick.AddListener(() => ui.OpenSettings());
            records.onClick.AddListener(() => ui.OpenRecords());
            tutorial.onClick.AddListener(() => ui.OpenTutorial());
            shop.onClick.AddListener(ui.OpenShop);
            campaign.onClick.AddListener(ui.OpenCampaign);
        }

        private void RefreshIllustration()
        {
            var artwork = CosmeticArt.Load(cosmeticService != null ? cosmeticService.Current.Id : CosmeticCatalog.Classic.Id);
            var preview = artwork && artwork.Preview ? artwork.Preview : defaultIllustration;
            if (!snakeIllustration && preview)
            {
                snakeIllustration = UIFactory.Artwork("SelectedStyleIllustration", transform, preview, 0, 0, 1, 1, Color.white);
                PlaceIllustration(snakeIllustration.transform);
            }
            if (snakeIllustration)
            {
                snakeIllustration.sprite = preview;
                snakeIllustration.type = Image.Type.Simple;
                snakeIllustration.preserveAspect = true;
                snakeIllustration.color = Color.white;
                snakeIllustration.gameObject.SetActive(preview != null);
            }
            if (fallbackIllustration) fallbackIllustration.SetActive(preview == null);
        }

        private void OnDestroy()
        {
            if (cosmeticService != null) cosmeticService.Changed -= RefreshIllustration;
            cosmeticService = null;
        }

        public void Refresh(GameManager game)
        {
            if (fallbackLetters != null)
            {
                string letters = L10n.Tr("СЛОВО", "WORDS");
                for (int i = 0; i < fallbackLetters.Length; i++) if (fallbackLetters[i]) fallbackLetters[i].text = letters[i].ToString();
            }
            var progress = game.Progression;
            int level = Mathf.Clamp(progress.UnlockedLevel, 1, ProgressionService.LevelCount);
            bool completed = progress.CompletedLevels >= ProgressionService.LevelCount;
            nextLevel.text = completed ? L10n.Tr("Кампания пройдена", "Campaign complete") : L10n.Tr("Уровень ", "Level ") + level;
            nextGoal.text = progress.CompletedLevels + " / " + ProgressionService.LevelCount + L10n.Tr(" цитат", " quotes");
            best.text = L10n.Tr("Лучший счёт: ", "Best score: ") + game.Settings.highScore;
        }
    }
}
