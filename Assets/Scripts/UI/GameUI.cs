using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    [DisallowMultipleComponent]
    public sealed class GameUI : MonoBehaviour
    {
        [SerializeField] private RectTransform safeRoot;
        [SerializeField] private Image backdrop;
        [SerializeField] private RectTransform boardRect;
        [SerializeField] private GameObject hud;
        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private TMP_Text wordLabel;
        [SerializeField] private TMP_Text wordProgress;
        [SerializeField] private TMP_Text quoteLabel;
        [SerializeField] private TMP_Text lengthLabel;
        [SerializeField] private TMP_Text comboLabel;
        [SerializeField] private TMP_Text obstacleLabel;
        [SerializeField] private TMP_Text timeLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Image feedbackImage;
        [SerializeField] private GameObject directionButtons;
        [SerializeField] private GameObject swipeHint;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button returnToMenuButton;
        [SerializeField] private Button leftButton;
        [SerializeField] private Button downButton;
        [SerializeField] private Button upButton;
        [SerializeField] private Button rightButton;
        [SerializeField] private MainMenuUI mainMenu;
        [SerializeField] private ModesUI modes;
        [SerializeField] private PauseUI pause;
        [SerializeField] private SettingsUI settings;
        [SerializeField] private GameOverUI gameOver;
        [SerializeField] private TutorialUI tutorial;
        [SerializeField] private RecordsUI records;
        [SerializeField] private GameObject wordComplete;
        [SerializeField] private TMP_Text completedWordLabel;
        [SerializeField] private TMP_Text bonusLabel;
        [SerializeField] private TMP_Text completedStatsLabel;
        [SerializeField] private TMP_Text completedChallengeLabel;
        [SerializeField] private TMP_Text nextWordCaption;
        [SerializeField] private Button nextWordButton;
        [SerializeField] private CampaignUI campaign;
        [SerializeField] private BattlePassUI battlePass;
        [SerializeField] private DailyTasksUI dailyTasks;
        [SerializeField] private EnergyUI energy;
        [SerializeField] private LevelCompleteUI levelComplete;
        [SerializeField] private GameObject countdown;
        [SerializeField] private TMP_Text countdownNumber;
        [SerializeField] private InterstitialAdUI interstitial;
        [SerializeField] private ShopUI shop;

        private enum LocalScreen { None, Modes, Settings, Records, Tutorial, Campaign, BattlePass, DailyTasks, Shop }
        private GameManager game;
        private SnakeInput directionInput;
        private Vector2 controlsLayoutSize;
        private bool laidOutWithButtons, laidOutForCampaign, laidOutForTimer;
        private RectTransform statsBar;
        private RectTransform wordMeterFill;
        private LocalScreen localScreen;
        private GameState lastState;
        private Coroutine feedback;
        private bool energyVisible;
        private readonly Stack<LocalScreen> navigation = new Stack<LocalScreen>();
        private readonly StringBuilder wordBuilder = new StringBuilder(300);

        public RectTransform BoardRect => boardRect;

        public void BuildLayout(TMP_FontAsset font, Sprite roundedSprite)
        {
            if (!GetComponent<RectTransform>()) gameObject.AddComponent<RectTransform>();
            var canvas = GetComponent<Canvas>();
            if (!canvas) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = GetComponent<CanvasScaler>();
            if (!scaler) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (!GetComponent<GraphicRaycaster>()) gameObject.AddComponent<GraphicRaycaster>();

            var art = Resources.Load<NeonArt>("NeonArt");
            backdrop = UIFactory.Artwork("NeonBackdrop", transform, art ? art.Background : null, 0, 0, 1, 1,
                art && art.Background ? new Color(.45f, .66f, .91f, 1f) : UIFactory.Background, false);
            safeRoot = UIFactory.Rect("SafeArea", transform, 0, 0, 1, 1);
            safeRoot.gameObject.AddComponent<SafeAreaController>();
            BuildHUD(font, roundedSprite);

            var menuRect = UIFactory.Screen("MainMenu", safeRoot, font, roundedSprite);
            mainMenu = menuRect.gameObject.AddComponent<MainMenuUI>();
            mainMenu.Build(font, roundedSprite);
            var modesRect = UIFactory.Screen("Modes", safeRoot, font, roundedSprite);
            modes = modesRect.gameObject.AddComponent<ModesUI>(); modes.Build(font, roundedSprite);
            var pauseRect = UIFactory.Screen("Pause", safeRoot, font, roundedSprite, true);
            pause = pauseRect.gameObject.AddComponent<PauseUI>(); pause.Build(font, roundedSprite);
            var settingsRect = UIFactory.Screen("Settings", safeRoot, font, roundedSprite);
            settings = settingsRect.gameObject.AddComponent<SettingsUI>(); settings.Build(font, roundedSprite);
            var overRect = UIFactory.Screen("GameOver", safeRoot, font, roundedSprite, true);
            gameOver = overRect.gameObject.AddComponent<GameOverUI>(); gameOver.Build(font, roundedSprite);
            var tutorialRect = UIFactory.Screen("Tutorial", safeRoot, font, roundedSprite);
            tutorial = tutorialRect.gameObject.AddComponent<TutorialUI>(); tutorial.Build(font, roundedSprite);
            var recordsRect = UIFactory.Screen("Records", safeRoot, font, roundedSprite);
            records = recordsRect.gameObject.AddComponent<RecordsUI>(); records.Build(font, roundedSprite);
            var campaignRect = UIFactory.Screen("Campaign", safeRoot, font, roundedSprite);
            campaign = campaignRect.gameObject.AddComponent<CampaignUI>(); campaign.Build(font, roundedSprite);
            var passRect = UIFactory.Screen("BattlePass", safeRoot, font, roundedSprite);
            battlePass = passRect.gameObject.AddComponent<BattlePassUI>(); battlePass.Build(font, roundedSprite);
            var tasksRect = UIFactory.Screen("DailyTasks", safeRoot, font, roundedSprite);
            dailyTasks = tasksRect.gameObject.AddComponent<DailyTasksUI>(); dailyTasks.Build(font, roundedSprite);
            BuildShop(font, roundedSprite);
            BuildWordComplete(font, roundedSprite);
            var victoryRect = UIFactory.Screen("LevelComplete", safeRoot, font, roundedSprite, true);
            levelComplete = victoryRect.gameObject.AddComponent<LevelCompleteUI>(); levelComplete.Build(font, roundedSprite);
            var energyRect = UIFactory.Screen("Energy", safeRoot, font, roundedSprite, true);
            energy = energyRect.gameObject.AddComponent<EnergyUI>(); energy.Build(font, roundedSprite);
            BuildInterstitial(font, roundedSprite);
            BuildReturnToMenu(font, roundedSprite);

            hud.SetActive(false);
            mainMenu.gameObject.SetActive(true);
            modes.gameObject.SetActive(false);
            pause.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
            gameOver.gameObject.SetActive(false);
            tutorial.gameObject.SetActive(false);
            records.gameObject.SetActive(false);
            wordComplete.SetActive(false);
            campaign.gameObject.SetActive(false);
            battlePass.gameObject.SetActive(false);
            dailyTasks.gameObject.SetActive(false);
            shop.gameObject.SetActive(false);
            energy.gameObject.SetActive(false);
            levelComplete.gameObject.SetActive(false);
        }

        private void BuildShop(TMP_FontAsset font, Sprite sprite)
        {
            var rect = UIFactory.Screen("Shop", safeRoot, font, sprite);
            shop = rect.gameObject.AddComponent<ShopUI>();
            shop.Build(font, sprite);
        }

        private void BuildInterstitial(TMP_FontAsset font, Sprite sprite)
        {
            var rect = UIFactory.Screen("Interstitial", safeRoot, font, sprite, true);
            interstitial = rect.gameObject.AddComponent<InterstitialAdUI>();
            interstitial.Build(font, sprite);
            rect.gameObject.SetActive(false);
        }

        private void BuildReturnToMenu(TMP_FontAsset font, Sprite sprite)
        {
            returnToMenuButton = UIFactory.Button("ReturnToMenu", safeRoot, L10n.Tr("В меню", "Main menu"),
                .695f, .917f, .935f, .986f, font, sprite, UIFactory.PanelColor, 40);
            returnToMenuButton.gameObject.SetActive(false);
        }

        private void BuildHUD(TMP_FontAsset font, Sprite sprite)
        {
            var root = UIFactory.Rect("GameHUD", safeRoot, 0, 0, 1, 1);
            hud = root.gameObject;
            UIFactory.Label("ScoreHeading", root, L10n.Tr("Счёт", "Score"), .07f, .949f, .40f, .977f, 23, font, UIFactory.Muted, TextAlignmentOptions.Left);
            scoreLabel = UIFactory.Label("Score", root, "0", .07f, .901f, .40f, .951f, 60, font, UIFactory.White, TextAlignmentOptions.Left);
            scoreLabel.gameObject.AddComponent<UINumberPunch>();
            pauseButton = UIFactory.Button("PauseButton", root, "II", .82f, .914f, .93f, .974f, font, sprite, UIFactory.PanelColor, 46);
            modeLabel = UIFactory.Label("Mode", root, L10n.Tr("Классика", "Classic"), .43f, .910f, .77f, .944f, 23, font, UIFactory.Cyan, TextAlignmentOptions.Right);
            timeLabel = UIFactory.Label("Timer", root, "02:00", .43f, .945f, .77f, .976f, 28, font, UIFactory.Purple, TextAlignmentOptions.Right);
            UIFactory.Card("WordCard", root, .065f, .792f, .935f, .855f, sprite);
            wordLabel = UIFactory.Label("TargetWord", root, L10n.Tr("К О Т", "C A T"), .09f, .798f, .91f, .849f, 64, font, UIFactory.White);
            wordLabel.fontStyle = FontStyles.Bold;
            // A wide editor Game View leaves less vertical space than a portrait phone.
            // Keep the whole word readable instead of ellipsizing an entire first line.
            wordLabel.fontSizeMin = 32;
            wordProgress = UIFactory.Label("WordProgress", root, L10n.Tr("Собрано 0 / 3", "Collected 0 / 3"), .08f, .761f, .92f, .789f, 23, font, UIFactory.Muted);
            quoteLabel = UIFactory.Label("QuoteProgress", root, "", .075f, .675f, .925f, .758f, 36, font, UIFactory.Muted);
            quoteLabel.fontSizeMin = 30;
            boardRect = UIFactory.Rect("BoardViewport", root, .06f, .19f, .94f, .795f);

            statusLabel = UIFactory.Label("Status", root, string.Empty, .07f, .162f, .93f, .187f, 21, font, UIFactory.Muted);
            UIFactory.Label("LengthHeading", root, L10n.Tr("Длина", "Length"), .07f, .124f, .29f, .153f, 22, font, UIFactory.Muted, TextAlignmentOptions.Left);
            lengthLabel = UIFactory.Label("Length", root, "4", .07f, .086f, .29f, .127f, 42, font, UIFactory.Green, TextAlignmentOptions.Left);
            UIFactory.Label("ObstacleHeading", root, L10n.Tr("Блоки", "Blocks"), .36f, .124f, .64f, .153f, 22, font, UIFactory.Muted);
            obstacleLabel = UIFactory.Label("Obstacles", root, "0", .36f, .086f, .64f, .127f, 42, font, UIFactory.Purple);
            UIFactory.Label("ComboHeading", root, L10n.Tr("Серия", "Combo"), .71f, .124f, .93f, .153f, 22, font, UIFactory.Muted, TextAlignmentOptions.Right);
            comboLabel = UIFactory.Label("Combo", root, "x1", .71f, .086f, .93f, .127f, 42, font, UIFactory.Cyan, TextAlignmentOptions.Right);
            comboLabel.gameObject.AddComponent<UINumberPunch>();
            var controls = UIFactory.Rect("DirectionButtons", root, .22f, .018f, .78f, .265f);
            directionButtons = controls.gameObject;
            leftButton = CreateDirectionButton("Left", controls);
            downButton = CreateDirectionButton("Down", controls);
            upButton = CreateDirectionButton("Up", controls);
            rightButton = CreateDirectionButton("Right", controls);
            ConfigureDirectionPad();
            swipeHint = UIFactory.Label("SwipeHint", root, L10n.Tr("Свайп — поворот   •   WASD / стрелки", "Swipe to turn   •   WASD / arrow keys"), .06f, .023f, .94f, .07f, 23, font, UIFactory.Muted).gameObject;
            feedbackImage = UIFactory.Panel("WordFeedback", root, .08f, .758f, .92f, .761f, new Color(1, 1, 1, 0), sprite).GetComponent<Image>();
            var ready = UIFactory.Card("Countdown", root, .28f, .423f, .72f, .610f, sprite);
            countdown = ready.gameObject;
            UIFactory.Label("Heading", ready, L10n.Tr("Приготовься", "Get ready"), .06f, .72f, .94f, .93f, 32, font, UIFactory.White);
            countdownNumber = UIFactory.Label("Number", ready, "3", .08f, .02f, .92f, .74f, 172, font, UIFactory.Cyan);
            countdownNumber.fontStyle = FontStyles.Bold;
            countdownNumber.gameObject.AddComponent<UINumberPunch>();
            countdown.SetActive(false);
            ApplyPlayLayout(true, false, GetComponent<CanvasScaler>().referenceResolution);
        }

        private void BuildWordComplete(TMP_FontAsset font, Sprite sprite)
        {
            var panel = UIFactory.Screen("WordComplete", safeRoot, font, sprite, true);
            wordComplete = panel.gameObject;
            UIFactory.Label("Badge", panel, L10n.Tr("Слово собрано", "Word complete"), .1f, .757f, .9f, .805f, 27, font, UIFactory.Muted);
            var title = UIFactory.Label("Heading", panel, L10n.Tr("Отлично!", "Great!"), .08f, .662f, .92f, .755f, 78, font, UIFactory.White);
            title.fontStyle = FontStyles.Bold;
            completedWordLabel = UIFactory.Label("Word", panel, L10n.Tr("КОТ", "CAT"), .08f, .555f, .92f, .636f, 78, font, UIFactory.White);
            completedWordLabel.fontStyle = FontStyles.Bold;
            completedWordLabel.characterSpacing = 2;
            bonusLabel = UIFactory.Label("Bonus", panel, L10n.Tr("+100 очков", "+100 points"), .1f, .465f, .9f, .55f, 66, font, UIFactory.Green);
            completedStatsLabel = UIFactory.Label("Statistics", panel, L10n.Tr("Счёт: 130\nДлина змейки: 7", "Score: 130\nSnake length: 7"), .1f, .344f, .9f, .45f, 34, font, UIFactory.Muted);
            nextWordButton = UIFactory.Button("NextWord", panel, L10n.Tr("Дальше", "Next"), .13f, .224f, .87f, .306f, font, sprite, UIFactory.Cyan, 42, true);
            nextWordCaption = nextWordButton.GetComponentInChildren<TMP_Text>();
            completedChallengeLabel = UIFactory.Label("Challenge", panel, L10n.Tr("Продолжим собирать слова.", "Let's collect more words."), .1f, .121f, .9f, .203f, 29, font, UIFactory.Muted);
        }

        public void Initialize(GameManager manager)
        {
            if (game == manager) return;
            Unsubscribe();
            game = manager;
            directionInput = game.GetComponent<SnakeInput>();
            directionInput.BackPressed += GoBack;
            ConfigureDirectionPad();
            ConfigureVisualTheme();
            lastState = game.State;
            mainMenu.Initialize(this, game);
            modes.Initialize(this, game);
            pause.Initialize(this, game);
            settings.Initialize(this, game);
            gameOver.Initialize(this, game);
            tutorial.Initialize(this, game);
            records.Initialize(this);
            campaign.Initialize(this, game);
            battlePass.Initialize(this, game);
            dailyTasks.Initialize(this, game);
            energy.Initialize(this, game);
            levelComplete.Initialize(this, game);
            if (!shop) BuildShop(scoreLabel.font, pauseButton.GetComponent<Image>().sprite);
            shop.Initialize(this, game);
            if (!interstitial) BuildInterstitial(scoreLabel.font, pauseButton.GetComponent<UnityEngine.UI.Image>().sprite);
            interstitial.Initialize(game);
            if (!returnToMenuButton) BuildReturnToMenu(scoreLabel.font, pauseButton.image.sprite);
            returnToMenuButton.onClick.AddListener(() => { game.PlayButtonClick(); game.ShowMenu(); });
            ConfigureWordResult();
            controlsLayoutSize = Vector2.zero;
            RefreshSwipeHint();
            pauseButton.onClick.AddListener(() => { game.PlayButtonClick(); game.Pause(); });
            BindDirection(leftButton, Vector2Int.left);
            BindDirection(downButton, Vector2Int.down);
            BindDirection(upButton, Vector2Int.up);
            BindDirection(rightButton, Vector2Int.right);
            nextWordButton.onClick.AddListener(() => { game.PlayButtonClick(); game.ContinueAfterWord(); });
            UIFactory.ApplyTheme(transform);
            game.Changed += Refresh;
            L10n.Changed += RefreshLocale;
            game.OnWrongLetter += HandleWrongLetter;
            game.OnCorrectLetter += HandleCorrectLetter;
            Refresh();
        }

        private void ConfigureVisualTheme()
        {
            backdrop.sprite = null;
            backdrop.color = UIFactory.Background;
            UIShadedSurface.Apply(backdrop, .14f);
            pauseButton.image.color = UIFactory.PanelColor;
            var pauseCaption = pauseButton.transform.Find("Caption");
            pauseCaption.gameObject.SetActive(false);
            if (!pauseButton.transform.Find("PauseIcon"))
            {
                var icon = UIFactory.Rect("PauseIcon", pauseButton.transform, .33f, .30f, .67f, .70f);
                UIFactory.Panel("LeftBar", icon, 0, 0, .35f, 1, UIFactory.White);
                UIFactory.Panel("RightBar", icon, .65f, 0, 1, 1, UIFactory.White);
            }
            // Keep menu and overlay surfaces opaque over the calmer background.
            foreach (var screen in safeRoot.GetComponentsInChildren<UIScreenMotion>(true))
                if (screen.TryGetComponent<Image>(out var surface))
                {
                    var color = UIFactory.Background;
                    color.a = screen.transform.parent == safeRoot ? 1f : surface.color.a;
                    surface.color = color;
                    UIShadedSurface.Apply(surface, .08f);
                }
            var wordCard = hud.transform.Find("WordCard");
            if (wordCard != null && wordCard.TryGetComponent<Image>(out var card))
            {
                card.color = UIFactory.PanelColor;
                UIShadedSurface.Apply(card, .10f);
                var shadow = card.GetComponent<Shadow>();
                if (shadow != null) shadow.effectDistance = new Vector2(0, -3);
            }
            if (wordMeterFill == null)
            {
                var track = UIFactory.Panel("WordMeter", hud.transform, .09f, .790f, .91f, .793f,
                    new Color32(63, 85, 98, 255));
                wordMeterFill = UIFactory.Panel("Fill", track, 0, 0, 0, 1, UIFactory.Cyan);
            }
            scoreLabel.fontSize = scoreLabel.fontSizeMax = 56;
            UIFactory.SetFontRange(modeLabel, 29, 38);
            UIFactory.SetFontRange(timeLabel, 30, 38);
            UIFactory.SetFontRange(statusLabel, 30, 38);
            UIFactory.SetFontRange(swipeHint.GetComponent<TMP_Text>(), 31, 38);
            UIFactory.SetFontRange(quoteLabel, 30, 40);
            UIFactory.SetFontRange(completedStatsLabel, 32, 40);
            UIFactory.SetFontRange(completedChallengeLabel, 31, 38);
            UIFactory.SetFontRange(wordProgress, 29, 35);
            wordProgress.alignment = TextAlignmentOptions.Left;
            wordLabel.alignment = TextAlignmentOptions.Left;
            wordLabel.textWrappingMode = TextWrappingModes.NoWrap;
            modeLabel.alignment = timeLabel.alignment = TextAlignmentOptions.Right;
            foreach (string name in new[] { "ScoreHeading", "LengthHeading", "ObstacleHeading", "ComboHeading" })
            {
                var heading = hud.transform.Find(name).GetComponent<TMP_Text>();
                UIFactory.SetFontRange(heading, 31, 38);
            }
            wordLabel.characterSpacing = 1;
        }

        private void ConfigureWordResult()
        {
            var panel = wordComplete.transform;
            panel.Find("Heading").gameObject.SetActive(false);
            var card = panel.Find("WordSummary");
            if (!card)
            {
                card = UIFactory.Card("WordSummary", panel, .08f, .455f, .92f, .756f, nextWordButton.image.sprite);
                card.SetAsFirstSibling();
            }
            var heading = panel.Find("Badge").GetComponent<TMP_Text>();
            UIFactory.SetBounds(heading.transform, .08f, .774f, .92f, .858f);
            heading.alignment = TextAlignmentOptions.Left;
            heading.color = UIFactory.White;
            heading.fontStyle = FontStyles.Bold;
            UIFactory.SetFontRange(heading, 42, 60);
            UIFactory.SetBounds(completedWordLabel.transform, .105f, .637f, .895f, .730f);
            UIFactory.SetBounds(bonusLabel.transform, .105f, .565f, .895f, .638f);
            UIFactory.SetBounds(completedStatsLabel.transform, .105f, .468f, .895f, .558f);
            UIFactory.SetBounds(completedChallengeLabel.transform, .09f, .305f, .91f, .433f);
            UIFactory.SetBounds(nextWordButton.transform, .08f, .182f, .92f, .269f);
        }

        private void BindDirection(Button button, Vector2Int direction)
        {
            var press = button.GetComponent<DirectionPress>();
            press.Initialize(() => directionInput.SubmitDirection(direction), directionInput.SetPadHeld);
            button.onClick.AddListener(() => { if (!press.ConsumePointerClick()) directionInput.SubmitDirection(direction); });
        }

        private void ConfigureDirectionPad()
        {
            if (!directionButtons.TryGetComponent<DirectionPadGraphic>(out var pad))
                pad = directionButtons.AddComponent<DirectionPadGraphic>();
            pad.Configure(Vector2Int.zero);
            ConfigureDirectionButton(leftButton, Vector2Int.left);
            ConfigureDirectionButton(downButton, Vector2Int.down);
            ConfigureDirectionButton(upButton, Vector2Int.up);
            ConfigureDirectionButton(rightButton, Vector2Int.right);

            statsBar = hud.transform.Find("StatsBar") as RectTransform;
            if (statsBar) return;
            statsBar = UIFactory.Panel("StatsBar", hud.transform, .065f, .08f, .935f, .125f,
                UIFactory.PanelColor, pauseButton.image.sprite);
            statsBar.SetAsFirstSibling();
            var edge = new Color32(55, 77, 89, 255);
            UIFactory.Panel("FirstDivider", statsBar, .332f, .25f, .334f, .75f, edge);
            UIFactory.Panel("SecondDivider", statsBar, .666f, .25f, .668f, .75f, edge);
        }

        private static Button CreateDirectionButton(string name, RectTransform parent)
        {
            var rect = UIFactory.Rect(name, parent, 0, 0, 1, 1);
            var button = rect.gameObject.AddComponent<Button>();
            rect.gameObject.AddComponent<DirectionPress>();
            return button;
        }

        private static void ConfigureDirectionButton(Button button, Vector2Int direction)
        {
            var rect = (RectTransform)button.transform;
            // Each button owns a half-pad bounding box. The graphic clips hits to its quarter-circle.
            rect.anchorMin = new Vector2(Mathf.Max(0, direction.x), Mathf.Max(0, direction.y)) * .5f;
            rect.anchorMax = Vector2.one + new Vector2(Mathf.Min(0, direction.x), Mathf.Min(0, direction.y)) * .5f;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            // Saved canvases have four generic square buttons. Preserve their input bindings.
            if (button.TryGetComponent<Image>(out var oldFace))
            {
                oldFace.enabled = false;
                button.transform.Find("Caption")?.gameObject.SetActive(false);
                button.transform.Find("TopRim")?.gameObject.SetActive(false);
                if (button.TryGetComponent<UIButtonFeedback>(out var oldFeedback)) oldFeedback.enabled = false;
            }
            var arrow = rect.Find("Arrow") as RectTransform;
            if (!arrow) arrow = UIFactory.Rect("Arrow", rect, 0, 0, 1, 1);
            if (!arrow.TryGetComponent<DirectionPadGraphic>(out var graphic))
                graphic = arrow.gameObject.AddComponent<DirectionPadGraphic>();
            graphic.Configure(direction);
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.normalColor = UIFactory.Cyan;
            colors.highlightedColor = UIFactory.White;
            colors.pressedColor = UIFactory.Gold;
            colors.selectedColor = UIFactory.Cyan;
            colors.disabledColor = UIFactory.Muted;
            colors.fadeDuration = .06f;
            button.colors = colors;
        }

        private void LateUpdate()
        {
            if (game != null && hud.activeInHierarchy &&
                ((RectTransform)hud.transform).rect.size != controlsLayoutSize)
                RefreshPlayLayout();
        }

        private float LayoutDirectionButtons(Vector2 viewport, bool besideBoard, float boardTop)
        {
            controlsLayoutSize = viewport;
            float side = besideBoard ? Mathf.Min(viewport.x * .30f, viewport.y * .30f)
                : Mathf.Min(viewport.x * .50f, viewport.y * .215f);
            var rect = (RectTransform)directionButtons.transform;
            rect.anchorMin = rect.anchorMax = besideBoard
                ? new Vector2(.80f, boardTop * .44f - side / viewport.y * .5f)
                : new Vector2(.5f, .012f);
            rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.one * side;
            return rect.anchorMin.y + (controlsLayoutSize.y > 0 ? side / controlsLayoutSize.y : 0);
        }

        private void OnDestroy() { Unsubscribe(); }
        private void Unsubscribe()
        {
            L10n.Changed -= RefreshLocale;
            if (directionInput != null) directionInput.BackPressed -= GoBack;
            if (game == null) return;
            game.Changed -= Refresh;
            game.OnWrongLetter -= HandleWrongLetter;
            game.OnCorrectLetter -= HandleCorrectLetter;
        }
        private void RefreshLocale()
        {
            if (game == null) return;
            RefreshSwipeHint();
            Refresh();
        }

        private void RefreshSwipeHint()
        {
            swipeHint.GetComponent<TMP_Text>().text = Application.isMobilePlatform
                ? L10n.Tr("Удерживай палец для ускорения", "Hold your finger down to speed up")
                : L10n.Tr("Удержание — ускорение   •   Стрелки / WASD", "Hold to speed up   •   Arrow keys / WASD");
        }
        private void HandleWrongLetter() { StartFeedback(true); }
        private void HandleCorrectLetter() { StartFeedback(false); }
        private void StartFeedback(bool wrong)
        {
            if (feedback != null) StopCoroutine(feedback);
            feedback = StartCoroutine(AnimateFeedback(wrong));
        }

        public void OpenModes() { Open(LocalScreen.Modes); }
        public void OpenSettings() { Open(LocalScreen.Settings); }
        public void OpenRecords() { Open(LocalScreen.Records); }
        public void OpenTutorial() { Open(LocalScreen.Tutorial); }
        public void OpenCampaign() { Open(LocalScreen.Campaign); }
        public void OpenBattlePass() { Open(LocalScreen.BattlePass); }
        public void OpenDailyTasks() { Open(LocalScreen.DailyTasks); }
        public void OpenShop() { game.Purchases.Refresh(); Open(LocalScreen.Shop); }
        internal void SetShopPreviewsPaused(bool paused)
        {
            if (shop && shop.isActiveAndEnabled) shop.SetPreviewsVisible(!paused);
        }
        public void GoBack()
        {
            var purchases = game.Purchases;
            if (game.RewardedAdBusy || game.InterstitialAds.IsShowing ||
                purchases.State == PurchaseState.Purchasing || purchases.State == PurchaseState.Restoring)
                return;
            if (energyVisible) CloseEnergy();
            else if (localScreen != LocalScreen.None) CloseLocalScreen();
            else if (game.State == GameState.LevelComplete) game.ShowMenu();
            else if (game.State == GameState.Paused) game.Resume();
            else game.Pause();
        }
        public void ShowEnergyDepleted(int levelId)
        {
            energy.SetLevel(levelId);
            energyVisible = true;
            Refresh();
        }
        public void CloseEnergy()
        {
            if (game.InterstitialAds != null && game.InterstitialAds.IsShowing) return;
            game.PlayButtonClick();
            if (game.RewardedEnergy.State == RewardedEnergyState.EditorChoice)
                game.ResolveEditorRewardedTest(RewardedEnergyOutcome.Cancelled);
            energyVisible = false;
            Refresh();
        }
        private void Open(LocalScreen screen)
        {
            game.RunResultTransition(() =>
            {
                game.PlayButtonClick();
                if (screen == LocalScreen.Campaign) campaign.SelectNextLevel();
                if (screen != localScreen) navigation.Push(localScreen);
                localScreen = screen;
                Refresh();
            });
        }
        public void CloseLocalScreen()
        {
            game.RunResultTransition(() =>
            {
                game.PlayButtonClick();
                localScreen = navigation.Count > 0 ? navigation.Pop() : LocalScreen.None;
                Refresh();
            });
        }
        public void CompleteTutorial()
        {
            game.PlayButtonClick();
            localScreen = LocalScreen.None;
            navigation.Clear();
            if (game.State == GameState.Tutorial) game.CompleteTutorial();
            else
            {
                game.Settings.tutorialCompleted = true;
                game.UpdateSettings();
                Refresh();
            }
        }

        private void Refresh()
        {
            if (game == null) return;
            if (game.State != lastState)
            {
                localScreen = LocalScreen.None;
                navigation.Clear();
                energyVisible = false;
            }
            bool baseScreen = localScreen == LocalScreen.None;
            bool ready = game.State == GameState.Ready;
            bool acceptsDirection = ready || game.State == GameState.Playing;
            bool inGame = (acceptsDirection || game.State == GameState.Countdown) && baseScreen;
            hud.SetActive(inGame);
            returnToMenuButton.gameObject.SetActive(baseScreen && (inGame || game.State == GameState.WordComplete) && !energyVisible &&
                (game.InterstitialAds == null || !game.InterstitialAds.IsShowing));
            backdrop.gameObject.SetActive(game.State == GameState.MainMenu || game.State == GameState.Tutorial);
            mainMenu.gameObject.SetActive(game.State == GameState.MainMenu && localScreen == LocalScreen.None);
            modes.gameObject.SetActive(localScreen == LocalScreen.Modes);
            pause.gameObject.SetActive(game.State == GameState.Paused && localScreen == LocalScreen.None);
            settings.gameObject.SetActive(localScreen == LocalScreen.Settings);
            records.gameObject.SetActive(localScreen == LocalScreen.Records);
            tutorial.gameObject.SetActive(game.State == GameState.Tutorial || localScreen == LocalScreen.Tutorial);
            gameOver.gameObject.SetActive(game.State == GameState.GameOver && baseScreen);
            wordComplete.SetActive(game.State == GameState.WordComplete && baseScreen);
            campaign.gameObject.SetActive(localScreen == LocalScreen.Campaign);
            battlePass.gameObject.SetActive(localScreen == LocalScreen.BattlePass);
            dailyTasks.gameObject.SetActive(localScreen == LocalScreen.DailyTasks);
            shop.gameObject.SetActive(localScreen == LocalScreen.Shop);
            levelComplete.gameObject.SetActive(game.State == GameState.LevelComplete && baseScreen);
            energy.gameObject.SetActive(energyVisible);
            countdown.SetActive(game.State == GameState.Countdown);
            SetAnimatedNumber(countdownNumber, game.CountdownValue.ToString());
            pauseButton.interactable = inGame;
            leftButton.interactable = downButton.interactable = upButton.interactable = rightButton.interactable = acceptsDirection;
            directionButtons.SetActive(game.Settings.controlType == 1);
            swipeHint.SetActive(game.Settings.controlType == 0);
            RefreshPlayLayout();
            SetAnimatedNumber(scoreLabel, game.Score.ToString());
            modeLabel.text = game.IsCampaign ? L10n.Tr("Уровень ", "Level ") + game.CampaignLevel : UIFactory.ModeName(game.Mode);
            lengthLabel.text = game.SnakeLength.ToString();
            SetAnimatedNumber(comboLabel, "x" + game.Combo);
            obstacleLabel.text = game.ObstacleCount.ToString();
            timeLabel.gameObject.SetActive(game.Mode == GameMode.Timed);
            int seconds = Mathf.Max(0, Mathf.CeilToInt(game.TimeRemaining));
            timeLabel.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            statusLabel.color = ready ? UIFactory.Cyan : UIFactory.Muted;
            if (ready && game.WordsCompleted > 0)
                statusLabel.text = game.Settings.controlType == 1
                    ? L10n.Tr("Нажми стрелку, чтобы продолжить", "Press an arrow to continue")
                    : L10n.Tr("Свайпни по полю, чтобы продолжить", "Swipe on the board to continue");
            else if (ready)
                statusLabel.text = game.Settings.controlType == 1
                    ? L10n.Tr("Нажми стрелку, чтобы начать", "Press an arrow to start")
                    : L10n.Tr("Свайпни по полю, чтобы начать", "Swipe on the board to start");
            else
                statusLabel.text = L10n.LocalizeExisting(game.StatusMessage);
            DrawTargetWord();
            if (mainMenu.gameObject.activeSelf) mainMenu.Refresh(game);
            if (modes.gameObject.activeSelf) modes.Refresh();
            if (pause.gameObject.activeSelf) pause.Refresh(game);
            if (settings.gameObject.activeSelf) settings.Refresh(game);
            if (gameOver.gameObject.activeSelf) gameOver.Refresh(game);
            if (tutorial.gameObject.activeSelf) tutorial.Refresh(game.State == GameState.Tutorial);
            if (records.gameObject.activeSelf) records.Refresh(game);
            if (campaign.gameObject.activeSelf) campaign.Refresh(game);
            if (battlePass.gameObject.activeSelf) battlePass.Refresh(game);
            if (dailyTasks.gameObject.activeSelf) dailyTasks.Refresh(game);
            if (shop.gameObject.activeSelf) shop.Refresh(game);
            if (levelComplete.gameObject.activeSelf) levelComplete.Refresh(game);
            if (energyVisible) energy.Refresh(game);
            if (interstitial) interstitial.Refresh(game);
            completedWordLabel.text = game.LastCompletedWord;
            bonusLabel.text = "+" + game.LastWordBonus + L10n.Tr(" очков", " points");
            completedStatsLabel.text = L10n.Tr("Текущий счёт: ", "Current score: ") + game.Score + L10n.Tr("\nДлина змейки: ", "\nSnake length: ") + game.SnakeLength;
            nextWordCaption.text = game.PendingObstacles > 0 ? L10n.Tr("Дальше: +", "Next: +") + game.PendingObstacles + " " + BlockNoun(game.PendingObstacles) : L10n.Tr("Дальше", "Next");
            completedChallengeLabel.text = game.IsCampaign ?
                L10n.Tr("Собрано слов: ", "Words collected: ") + game.WordsCompleted + " / " + game.LevelWordGoal + "\n" + game.CampaignDefinition.QuoteAuthor :
                (game.PendingObstacles > 0 ? L10n.Tr("На поле появятся новые препятствия.\n", "New obstacles will appear on the board.\n") : string.Empty) +
                L10n.Tr("Темп: ", "Speed: ") + (1f / Mathf.Max(.01f, game.ActiveTickInterval)).ToString("0.0") + L10n.Tr(" клеток/сек", " cells/sec");

            lastState = game.State;
        }

        private static string BlockNoun(int count)
        {
            if (L10n.Language != GameLanguage.Russian) return count == 1 ? L10n.Tr("блок","block") : L10n.Tr("блоки","blocks");
            int lastTwo = count % 100;
            if (lastTwo >= 11 && lastTwo <= 14) return L10n.Tr("блоков", "blocks");
            if (count % 10 == 1) return L10n.Tr("блок", "block");
            return count % 10 >= 2 && count % 10 <= 4 ? L10n.Tr("блока", "blocks") : L10n.Tr("блоков", "blocks");
        }

        private static void SetAnimatedNumber(TMP_Text label, string value)
        {
            if (label.text == value) return;
            label.text = value;
            var motion = label.GetComponent<UINumberPunch>();
            if (motion != null && label.gameObject.activeInHierarchy) motion.Punch();
        }

        private void DrawTargetWord()
        {
            string target = game.TargetWord ?? string.Empty;
            wordBuilder.Clear();
            for (int i = 0; i < target.Length; i++)
            {
                if (i > 0) wordBuilder.Append(' ');
                if (i < game.CurrentIndex) wordBuilder.Append("<color=#62E2C4>");
                else if (i == game.CurrentIndex && !game.HardDifficulty) wordBuilder.Append("<color=#FFDC6C><u>");
                else wordBuilder.Append("<color=#AEC6DA>");
                wordBuilder.Append(target[i]);
                if (i == game.CurrentIndex && !game.HardDifficulty) wordBuilder.Append("</u>");
                wordBuilder.Append("</color>");
            }
            wordLabel.text = wordBuilder.ToString();
            if (wordMeterFill != null)
                wordMeterFill.anchorMax = new Vector2(target.Length > 0 ? Mathf.Clamp01((float)game.CurrentIndex / target.Length) : 0, 1);
            wordProgress.text = L10n.Tr("Буквы ", "Letters ") + game.CurrentIndex + " / " + target.Length +
                (game.IsCampaign ? L10n.Tr("   •   Слово ", "   •   Word ") + Mathf.Min(game.WordsCompleted + 1, game.LevelWordGoal) + " / " + game.LevelWordGoal : string.Empty);
            quoteLabel.gameObject.SetActive(game.IsCampaign);
            if (game.IsCampaign)
            {
                var definition = game.CampaignDefinition;
                wordBuilder.Clear();
                for (int i = 0; i < definition.QuoteWords.Count; i++)
                {
                    if (i > 0) wordBuilder.Append(' ');
                    wordBuilder.Append(i < game.WordsCompleted ? "<color=#62E2C4>" : i == game.WordsCompleted ? "<color=#EFF7FB><u>" : "<color=#AEC6DA>");
                    wordBuilder.Append(definition.QuoteWords[i]);
                    if (i == game.WordsCompleted) wordBuilder.Append("</u>");
                    wordBuilder.Append("</color>");
                }
                wordBuilder.Append("\n<size=85%>").Append(definition.QuoteAuthor).Append("</size>");
                quoteLabel.text = wordBuilder.ToString();
            }
        }

        private void RefreshPlayLayout()
        {
            Vector2 size = ((RectTransform)hud.transform).rect.size;
            bool buttons = game.Settings.controlType == 1;
            bool timed = game.Mode == GameMode.Timed;
            if (size.x <= 0 || size.y <= 0) return;
            if (size != controlsLayoutSize || buttons != laidOutWithButtons || game.IsCampaign != laidOutForCampaign || timed != laidOutForTimer)
                ApplyPlayLayout(buttons, game.IsCampaign, size, timed);
        }

        private void ApplyPlayLayout(bool buttons, bool campaignLayout, Vector2 viewport, bool timed = false)
        {
            laidOutWithButtons = buttons;
            laidOutForCampaign = campaignLayout;
            laidOutForTimer = timed;
            // Measure vertical bands against the safe area's width, with limits for short screens.
            float aspect = viewport.x / viewport.y;
            float gap = Mathf.Clamp(.013f * aspect, .006f, .010f);
            float top = 1f - gap * 2;
            float header = Mathf.Clamp(.117f * aspect, .056f, .078f);
            float headerBase = top - header;
            float middle = (top + headerBase) * .5f;
            UIFactory.SetBounds(hud.transform.Find("ScoreHeading"), .065f, middle, .31f, top);
            UIFactory.SetBounds(scoreLabel.transform, .065f, headerBase, .31f, middle + gap);
            UIFactory.SetBounds(modeLabel.transform, .315f, timed ? middle : headerBase, .555f, top);
            UIFactory.SetBounds(timeLabel.transform, .315f, headerBase, .555f, middle);
            float pauseSide = Mathf.Min(viewport.x * .108f, viewport.y * header);
            UIFactory.SetSizeAtAnchor((RectTransform)pauseButton.transform, new Vector2(.638f, middle), Vector2.one * pauseSide);
            if (returnToMenuButton)
            {
                float halfHeight = pauseSide / viewport.y * .5f;
                UIFactory.SetBounds(returnToMenuButton.transform, .712f, middle - halfHeight, .935f, middle + halfHeight);
            }

            float statsTop = headerBase - gap;
            float statsBottom = statsTop - Mathf.Clamp(.060f * aspect, .033f, .043f);
            UIFactory.SetBounds(statsBar, .065f, statsBottom, .935f, statsTop);
            PositionStat("LengthHeading", lengthLabel, .065f, statsBottom, statsTop);
            PositionStat("ObstacleHeading", obstacleLabel, .355f, statsBottom, statsTop);
            PositionStat("ComboHeading", comboLabel, .645f, statsBottom, statsTop);

            float wordTop = statsBottom - gap;
            float footerHeight = Mathf.Clamp(.054f * aspect, .028f, .036f);
            float wordBottom = wordTop - Mathf.Clamp(.155f * aspect, .078f, .103f);
            UIFactory.SetBounds(hud.transform.Find("WordCard"), .065f, wordBottom, .935f, wordTop);
            UIFactory.SetBounds(wordLabel.transform, .092f, wordBottom + footerHeight, .908f, wordTop - gap * .45f);
            UIFactory.SetBounds(wordProgress.transform, .092f, wordBottom + gap * .35f, .67f, wordBottom + footerHeight);
            float meterY = wordBottom + footerHeight * .53f;
            if (wordMeterFill)
                UIFactory.SetBounds(wordMeterFill.parent, .70f, meterY - .0035f, .905f, meterY + .0035f);
            UIFactory.SetBounds(feedbackImage.transform, .092f, wordBottom, .908f, wordBottom + .002f);
            float quoteTop = wordBottom - gap;
            float quoteBottom = quoteTop - Mathf.Clamp(.132f * aspect, .068f, .086f);
            UIFactory.SetBounds(quoteLabel.transform, .065f, quoteBottom, .935f, quoteTop);
            float boardTop = (campaignLayout ? quoteBottom : wordBottom) - gap;
            bool besideBoard = buttons && aspect >= .70f;
            float padTop = LayoutDirectionButtons(viewport, besideBoard, boardTop);
            float statusBottom = buttons ? padTop + gap : .059f;
            float statusTop = besideBoard ? boardTop - gap : statusBottom + Mathf.Clamp(.063f * aspect, .032f, .045f);
            statusLabel.alignment = besideBoard ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Center;
            UIFactory.SetBounds(statusLabel.transform, besideBoard ? .649f : .065f, statusBottom, besideBoard ? .951f : .935f, statusTop);
            UIFactory.SetBounds(swipeHint.transform, .065f, .012f, .935f, .052f);
            UIFactory.SetBounds(boardRect, besideBoard ? .052f : .06f, besideBoard ? .040f : statusTop + gap,
                besideBoard ? .622f : .94f, boardTop);
        }

        private void PositionStat(string name, TMP_Text value, float left, float bottom, float top)
        {
            var heading = hud.transform.Find(name).GetComponent<TMP_Text>();
            heading.alignment = TextAlignmentOptions.Right;
            heading.rectTransform.anchorMin = new Vector2(left + .010f, bottom);
            heading.rectTransform.anchorMax = new Vector2(left + .168f, top);
            value.alignment = TextAlignmentOptions.Left;
            value.rectTransform.anchorMin = new Vector2(left + .172f, bottom);
            value.rectTransform.anchorMax = new Vector2(left + .286f, top);
        }

        private IEnumerator AnimateFeedback(bool wrong)
        {
            Color color = wrong ? UIFactory.Red : UIFactory.Green;
            float duration = wrong ? .4f : .25f;
            float elapsed = 0;
            var rect = wordLabel.rectTransform;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                color.a = 1 - t;
                feedbackImage.color = color;
                rect.anchoredPosition = wrong ? new Vector2(Mathf.Sin(t * Mathf.PI * 8) * (1 - t) * 10, 0) : Vector2.zero;
                rect.localScale = wrong ? Vector3.one : Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * .035f);
                yield return null;
            }
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            color.a = 0;
            feedbackImage.color = color;
            feedback = null;
        }
    }
}
