using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;

namespace SnakeWords
{
    [DefaultExecutionOrder(100)]
    public sealed class GameManager : MonoBehaviour
    {
        private const float HeldMovementRate = 2f;
        private const float BarrierTurnWindow = .12f;
        [SerializeField] private GameConfig config;
        [SerializeField] private WordDatabase database;
        [SerializeField] private GameUI ui;
        [SerializeField] private BoardView board;
        [SerializeField] private SnakeInput input;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private bool startInGame;

        private GameStateManager states;
        private SaveManager save;
        private GridManager grid;
        private SnakeController snake;
        private LetterSpawner letters;
        private WordManager words;
        private ScoreManager scores;
        private GameModeManager modes;
        private ProgressionService progression;
        private RewardedEnergyService rewardedEnergy;
        private RewardedReviveService rewardedRevive;
        private PurchaseService purchases;
        private CosmeticService cosmetics;
        private InterstitialAdService interstitialAds;
        private RewardedAdsConfig adConfig;
        private IInterstitialAdProvider interstitialProvider;
        private bool executingResultTransition;
        private bool destroying;
        private AsyncOperation unusedAssetCleanup;
        private string handledResultAttemptId;
        private float tickElapsed;
        private float barrierTurnRemaining;
        private double movementTime;
        private float hudElapsed;
        private float progressionElapsed;
        private float countdownRemaining;
        private GameState pausedFromState;
        private bool sessionRecorded = true;
        private int sessionWordsRecorded;
        private GameMode pendingMode;
        private int pendingCampaignLevel = 1;
        private string attemptId;
        private int wrongLetters;
        private int attemptEarnedXp;
        private bool sessionWrap;
        private bool sessionHard;
        private GameLanguage sessionLanguage;
        private WordDatabase fallbackDatabase;
        private ObstacleManager obstacles;
        private readonly HashSet<Vector2Int> pendingObstacles = new HashSet<Vector2Int>();

        public event Action Changed;
        public event Action<char, LetterResult> OnLetterCollected;
        public event Action OnCorrectLetter;
        public event Action OnWrongLetter;
        public event Action<string> OnWordCompleted;
        public event Action<GameMode, int> OnFirstWordCompleted = GameAnalytics.FirstWordCompleted;
        public event Action<GameMode, int, string, bool> OnRunFailed = GameAnalytics.RunFailed;
        public event Action<int> OnScoreChanged;
        public event Action<int> OnSnakeLengthChanged;
        public event Action OnGameOver;

        public GameState State => states?.State ?? GameState.MainMenu;
        public GameMode Mode => modes?.Mode ?? GameMode.Classic;
        public int Score => scores?.Score ?? 0;
        public int Combo => scores?.Combo ?? 1;
        public int WordsCompleted => scores?.WordsCompleted ?? 0;
        public int SnakeLength => snake?.Length ?? config.InitialLength;
        public string TargetWord => words?.TargetWord ?? string.Empty;
        public int CurrentIndex => words?.CurrentIndex ?? 0;
        public float TimeRemaining => modes?.RemainingSeconds ?? 120f;
        public int Level => modes?.Level ?? 1;
        public string StatusMessage { get; private set; } = string.Empty;
        public string LastCompletedWord => words?.LastCompletedWord ?? string.Empty;
        public int LastWordBonus => scores?.LastWordBonus ?? 0;
        public SaveData Settings => save.Data;
        public SnakeController Snake => snake;
        public LetterSpawner Letters => letters;
        public GridManager Grid => grid;
        public WordManager Words => words;
        public bool HardDifficulty => sessionHard;
        public int ObstacleCount => (obstacles?.Cells.Count ?? 0) - pendingObstacles.Count;
        public int PendingObstacles => pendingObstacles.Count;
        public IReadOnlyCollection<Vector2Int> ObstacleCells => obstacles?.Cells;
        private bool BoostActive => input && input.SpeedHeld;
        internal float MovementRate => BoostActive ? HeldMovementRate : 1f;
        internal float BaseTickInterval => modes?.TickInterval ?? config.TickInterval;
        public float ActiveTickInterval => BaseTickInterval / MovementRate;
        public float MovementProgress => barrierTurnRemaining > 0f ? 1f : Mathf.Clamp01(tickElapsed / BaseTickInterval);
        internal double MovementTime => movementTime;
        internal double MovementStepTime => movementTime - tickElapsed;
        public bool StartInGame { get => startInGame; set => startInGame = value; }
        public ProgressionService Progression => progression;
        public int ClassicHighScore => save.BestForMode(GameMode.Classic);
        public bool HasCompletedFirstWord => save.HasCompletedFirstWord;
        public bool HasCompletedFirstQuote => progression.CompletedLevels > 0;
        public bool HasEarnedThreeStars => progression.HasEarnedThreeStars;
        public RewardedEnergyService RewardedEnergy => rewardedEnergy;
        public RewardedReviveService RewardedRevive => rewardedRevive;
        public PurchaseService Purchases => purchases;
        public CosmeticService Cosmetics => cosmetics;
#if UNITY_EDITOR
        public bool MonetizationEnabled { get; private set; } = true;
#else
        public bool MonetizationEnabled => false;
#endif
        // Advertising entry points can be enabled independently from the purchase UI.
        public bool AdsEnabled
        {
            get
            {
#if UNITY_EDITOR
                return MonetizationEnabled;
#else
                return adConfig != null && adConfig.EnableAdsInPlayer;
#endif
            }
        }
        public bool RewardedRevivePlacementEnabled => AdsEnabled && (adConfig == null || adConfig.EnableRewardedRevive);
        public bool RewardedEnergyPlacementEnabled => AdsEnabled && (adConfig == null || adConfig.EnableRewardedEnergy);
        public bool InterstitialPlacementEnabled => AdsEnabled && (adConfig == null || adConfig.EnableInterstitial);
        public bool CanRequestRewardedEnergy => RewardedEnergyPlacementEnabled && !destroying &&
            (State == GameState.MainMenu || State == GameState.GameOver || State == GameState.LevelComplete) &&
            !RewardedAdBusy && (interstitialAds == null || !interstitialAds.IsShowing);
        public bool AttemptAssisted { get; private set; }
        public string AttemptId => attemptId;
        public bool CanRevive => State == GameState.GameOver && !AttemptAssisted && !string.IsNullOrEmpty(attemptId);
        public bool RewardedAdBusy => (rewardedRevive != null && rewardedRevive.IsBusy) ||
            (rewardedEnergy != null && (rewardedEnergy.State == RewardedEnergyState.Showing || rewardedEnergy.State == RewardedEnergyState.EditorChoice));
        public InterstitialAdService InterstitialAds => interstitialAds;
        public int CountdownValue => Mathf.CeilToInt(countdownRemaining);
        public float CountdownRemaining => countdownRemaining;
        public bool IsCampaign => Mode == GameMode.Levels;
        public int CampaignLevel => IsCampaign ? Level : 0;
        public int LevelWordGoal => IsCampaign ? modes.RequiredWords : 0;
        public GameLanguage SessionLanguage => sessionLanguage;
        public CampaignLevelDefinition CampaignDefinition => IsCampaign ? CampaignCatalog.Get(CampaignLevel, sessionLanguage) : null;
        public int CampaignSnakeLimit => Mathf.Min(28, grid.Capacity / 4);
        public int LastLevelStars { get; private set; }
        public int LastLevelXp { get; private set; }

        public void ConfigureInterstitialAds(IInterstitialAdProvider provider, Func<double> clock)
        {
            var previous = interstitialAds;
            interstitialAds = null;
            previous?.Dispose();
            interstitialProvider = provider;
            interstitialAds = new InterstitialAdService(provider, clock,
                adConfig ? adConfig.InterstitialGamesInterval : 3,
                adConfig ? adConfig.InterstitialCooldownSeconds : 120,
                adConfig ? adConfig.InterstitialGraceSeconds : 120,
                () => save.Data.commerce.removeAds,
                adConfig ? adConfig.InterstitialPlacement : AdPlacements.Interstitial);
            handledResultAttemptId = null;
        }

        public void ConfigureRewardedEnergy(IRewardedAdProvider provider)
        {
            if (rewardedEnergy != null)
            {
                rewardedEnergy.Changed -= HandleRewardedEnergyChanged;
                rewardedEnergy.FullScreenShown -= HandleRewardedAdShown;
                rewardedEnergy.Dispose();
            }
            rewardedEnergy = new RewardedEnergyService(progression, provider,
                adConfig ? adConfig.RewardedEnergyPlacement : AdPlacements.RewardedEnergy);
            rewardedEnergy.Changed += HandleRewardedEnergyChanged;
            rewardedEnergy.FullScreenShown += HandleRewardedAdShown;
        }

        public void ConfigureRewardedRevive(IRewardedAdProvider provider)
        {
            if (rewardedRevive != null)
            {
                rewardedRevive.Changed -= HandleRewardedEnergyChanged;
                rewardedRevive.FullScreenShown -= HandleRewardedAdShown;
                rewardedRevive.Dispose();
            }
            rewardedRevive = new RewardedReviveService(provider, IsReviveEligible, GrantRevive,
                adConfig ? adConfig.RewardedRevivePlacement : AdPlacements.RewardedRevive);
            rewardedRevive.Changed += HandleRewardedEnergyChanged;
            rewardedRevive.FullScreenShown += HandleRewardedAdShown;
            if (!string.IsNullOrEmpty(attemptId)) rewardedRevive.BeginAttempt(attemptId);
        }

        public void ConfigurePurchaseProvider(IPurchaseProvider provider)
        {
            if (purchases != null)
            {
                purchases.Changed -= HandlePurchaseChanged;
                purchases.Dispose();
            }
            purchases = new PurchaseService(save, provider);
            purchases.Changed += HandlePurchaseChanged;
            purchases.Initialize();
        }

        public void RunResultTransition(Action continuation)
        {
            if (destroying || continuation == null || RewardedAdBusy || (interstitialAds != null && interstitialAds.IsShowing)) return;
            if (executingResultTransition)
            {
                continuation();
                return;
            }
            bool resultScreen = State == GameState.GameOver || State == GameState.LevelComplete;
            if (!resultScreen || !InterstitialPlacementEnabled || interstitialAds == null || handledResultAttemptId == attemptId)
            {
                ExecuteResultTransition(continuation);
                return;
            }
            string completedAttempt = attemptId;
            GameState completedState = State;
            var service = interstitialAds;
            handledResultAttemptId = completedAttempt;
            service.TryShowAtResultBoundary(completedAttempt, () =>
            {
                if (destroying || !this || interstitialAds != service || attemptId != completedAttempt || State != completedState) return;
                ExecuteResultTransition(continuation);
            });
            Changed?.Invoke();
        }

        private void ExecuteResultTransition(Action continuation)
        {
            if (State == GameState.GameOver || State == GameState.LevelComplete)
                rewardedRevive?.InvalidateAttempt();
            executingResultTransition = true;
            try { continuation(); }
            finally
            {
                executingResultTransition = false;
                if (!destroying) Changed?.Invoke();
            }
        }

        public bool ResolveEditorInterstitialTest(InterstitialAdOutcome outcome)
        {
#if UNITY_EDITOR
            var simulated = interstitialProvider as EditorSimulatedInterstitialAdProvider;
            return simulated != null && simulated.Resolve(outcome);
#else
            return false;
#endif
        }

        public void Configure(GameConfig gameConfig, WordDatabase wordDatabase, GameUI gameUI,
            BoardView boardView, SnakeInput snakeInput, AudioManager gameAudio)
        {
            config = gameConfig;
            database = wordDatabase;
            ui = gameUI;
            board = boardView;
            input = snakeInput;
            audioManager = gameAudio;
        }

        private void Awake()
        {
            RuntimeFramePacing.Apply();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            save = new SaveManager();
            progression = new ProgressionService(save);
            cosmetics = new CosmeticService(save, progression);
            SyncRecords();
            purchases = new PurchaseService(save, PurchaseProviderFactory.Create(Resources.Load<PurchaseConfig>("PurchaseConfig")));
            adConfig = Resources.Load<RewardedAdsConfig>("RewardedAdsConfig");
            ConfigureInterstitialAds(InterstitialAdProviderFactory.Create(adConfig), null);
            ConfigureRewardedEnergy(RewardedAdProviderFactory.Create(adConfig));
            ConfigureRewardedRevive(RewardedAdProviderFactory.Create(adConfig));
            states = new GameStateManager();
            scores = new ScoreManager();
            modes = new GameModeManager();
            grid = new GridManager(config.Width, config.Height);
            snake = new SnakeController(grid, config.InitialLength);
            audioManager.Initialize(save.Data);
            input.Initialize(this, ui.BoardRect);
            board.Initialize(grid);
            board.ApplyCosmetic(cosmetics.Current);
            board.BindGame(this);
            ui.Initialize(this);
            states.Changed += HandleState;
            purchases.Changed += HandlePurchaseChanged;
            cosmetics.Changed += HandleCosmeticChanged;
            purchases.Initialize();
        }

        private void OnEnable() => Application.lowMemory += ReleaseUnusedAssets;
        private void OnDisable() => Application.lowMemory -= ReleaseUnusedAssets;

        private void ReleaseUnusedAssets()
        {
            if (unusedAssetCleanup == null || unusedAssetCleanup.isDone)
                unusedAssetCleanup = Resources.UnloadUnusedAssets();
        }

        private IEnumerator Start()
        {
            yield return L10n.Initialize();
            if (!isActiveAndEnabled || State != GameState.MainMenu || !sessionRecorded) yield break;
            if (startInGame) StartGame(GameMode.Classic);
            else ShowMenu();
        }

        private float cloudNext = 3f, cloudPoll;
        private bool cloudBusy;
        private void TickCloud()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            float now = UnityEngine.Time.realtimeSinceStartup;
            if (now < cloudPoll || (!cloudBusy && now < cloudNext)) return;
            cloudPoll = now + .5f;
            try
            {
                using var api = new UnityEngine.AndroidJavaClass("com.asteriagroup.play.GameApplication");
                if (!cloudBusy)
                {
                    cloudNext = now + 90f;
                    using var unity = new UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = unity.GetStatic<UnityEngine.AndroidJavaObject>("currentActivity");
                    api.CallStatic("startCloud", activity);
                    cloudBusy = true;
                    return;
                }
                string message = api.CallStatic<string>("pollCloud");
                if (message == "idle") { cloudBusy = false; return; }
                if (string.IsNullOrEmpty(message)) return;
                string[] parts = message.Split('\n');
                int token = int.Parse(parts[0]);
                string answer = "";
                try
                {
                    if (parts.Length == 3) answer = MergeCloud(parts[1], parts[2]);
                }
                finally { api.CallStatic("answerCloud", token, answer); }
            }
            catch (System.Exception e)
            {
                cloudBusy = false;
                cloudNext = now + 60f;
                UnityEngine.Debug.LogWarning("Cloud save deferred: " + e.GetType().Name);
            }
#endif
        }

        private string MergeCloud(string left, string right)
        {
            const string key = "SnakeWords.LocalCounterId";
            if (!PlayerPrefs.HasKey(key)) PlayerPrefs.SetString(key, Guid.NewGuid().ToString("N"));
            progression.Refresh();
            string result = save.MergeCloud(left, right, PlayerPrefs.GetString(key));
            if (State == GameState.MainMenu) Changed?.Invoke();
            SyncRecords();
            return result;
        }

        private void Update()
        {
            TickCloud();
            AdvanceClock(Time.unscaledDeltaTime);
        }

        public void AdvanceClock(float elapsedSeconds)
        {
            if (elapsedSeconds <= 0f || float.IsNaN(elapsedSeconds) || float.IsInfinity(elapsedSeconds)) return;
            progressionElapsed += elapsedSeconds;
            if (progressionElapsed >= 1f)
            {
                progressionElapsed %= 1f;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                RuntimeFramePacing.Apply();
#endif
                progression.Refresh();
                rewardedEnergy.Refresh();
                rewardedRevive.Refresh();
                Changed?.Invoke();
            }
            if (State == GameState.Countdown)
            {
                int previousValue = CountdownValue;
                countdownRemaining = Mathf.Max(0f, countdownRemaining - elapsedSeconds);
                if (countdownRemaining <= 0f)
                {
                    states.Set(GameState.Playing);
                }
                else if (CountdownValue != previousValue) Changed?.Invoke();
                // Time spent reading a word never advances the timed mode or the movement clock.
                return;
            }
            if (State != GameState.Playing) return;
            if (modes.AdvanceTime(elapsedSeconds))
            {
                EndGame(L10n.Tr("Время вышло. Отличная тренировка!", "Time is up. Great practice!"), "timeout");
                return;
            }
            AdvanceMovement(elapsedSeconds);
            if (Mode == GameMode.Timed)
            {
                hudElapsed += elapsedSeconds;
                if (hudElapsed >= 0.2f) { hudElapsed = 0; Changed?.Invoke(); }
            }
        }

        private void AdvanceMovement(float elapsedSeconds)
        {
            float interval = modes.TickInterval;
            float travel = elapsedSeconds * MovementRate;
            if (barrierTurnRemaining > 0f)
            {
                barrierTurnRemaining -= elapsedSeconds;
                if (barrierTurnRemaining > 0f && snake.PlannedDirection == snake.Direction) return;
            }
            else
            {
                float elapsed = tickElapsed + travel;
                if (elapsed < interval)
                {
                    movementTime += elapsed - tickElapsed;
                    tickElapsed = elapsed;
                    return;
                }

                movementTime += interval - tickElapsed;
                tickElapsed = 0f;
                // The head reaches the centre of the last safe cell on this frame.
                // Give the player time to see it there and turn, even while boosting.
                if (snake.PlannedDirection == snake.Direction)
                {
                    Vector2Int ahead = snake.NextCell(sessionWrap);
                    if (!grid.Contains(ahead) || obstacles.Contains(ahead))
                    {
                        barrierTurnRemaining = BarrierTurnWindow;
                        return;
                    }
                }
                travel = elapsed - interval;
            }

            // Accept at most one step and half a cell of carry after a slow frame.
            tickElapsed = Mathf.Min(travel, interval * .5f);
            movementTime += tickElapsed;
            Step();
        }

        public void StartGame(GameMode mode)
        {
            if (destroying || RewardedAdBusy || (interstitialAds != null && interstitialAds.IsShowing)) return;
            if (mode == GameMode.Levels)
            {
                progression.Refresh();
                StartLevel(progression.UnlockedLevel);
                return;
            }
            if (!executingResultTransition && (State == GameState.GameOver || State == GameState.LevelComplete))
            {
                RunResultTransition(() => StartGame(mode));
                return;
            }
            pendingMode = mode;
            pendingCampaignLevel = 0;
            if (!Settings.tutorialCompleted)
            {
                states.Set(GameState.Tutorial);
                return;
            }
            BeginSession(mode);
        }

        public bool StartLevel(int levelId)
        {
            if (destroying || RewardedAdBusy || (interstitialAds != null && interstitialAds.IsShowing)) return false;
            progression.Refresh();
            if (levelId < 1 || levelId > CampaignCatalog.TotalLevels)
            {
                StatusMessage = L10n.Tr("Такого уровня пока нет", "This level is not available");
                Changed?.Invoke();
                return false;
            }
            if (levelId > progression.UnlockedLevel)
            {
                StatusMessage = L10n.Tr("Сначала пройди предыдущий уровень", "Complete the previous level first");
                Changed?.Invoke();
                return false;
            }
            if (!sessionRecorded && IsCampaign && CampaignLevel == levelId &&
                (State == GameState.Ready || State == GameState.Countdown || State == GameState.Playing))
                return false;
            if (progression.Energy <= 0)
            {
                pendingCampaignLevel = levelId;
                ShowEnergyRefusal();
                return false;
            }
            if (!executingResultTransition && (State == GameState.GameOver || State == GameState.LevelComplete))
            {
                bool accepted = true;
                RunResultTransition(() => accepted = StartLevel(levelId));
                return accepted;
            }
            pendingMode = GameMode.Levels;
            pendingCampaignLevel = levelId;
            if (!Settings.tutorialCompleted)
            {
                states.Set(GameState.Tutorial);
                return true;
            }
            return BeginSession(GameMode.Levels);
        }

        public void CompleteTutorial()
        {
            if (State != GameState.Tutorial) return;
            Settings.tutorialCompleted = true;
            save.Save();
            BeginSession(pendingMode);
        }

        private bool BeginSession(GameMode mode)
        {
            if (mode == GameMode.Levels)
            {
                progression.Refresh();
                if (progression.Energy <= 0)
                {
                    ShowEnergyRefusal();
                    return false;
                }
            }
            GameLanguage nextLanguage = L10n.Language;
            var nextModes = new GameModeManager();
            if (mode == GameMode.Levels)
                nextModes.ConfigureCampaign(CampaignCatalog.Get(pendingCampaignLevel, nextLanguage), DateTime.Now.Date);
            else nextModes.Configure(mode, config.TickInterval, config.LetterCount, DateTime.Now.Date);
            int seed = mode == GameMode.Daily ? GameModeManager.DailySeed(DateTime.Now.Date) : Environment.TickCount;
            var wordRandom = new System.Random(seed);
            var letterRandom = new System.Random(unchecked(seed ^ 0x5F3759DF));
            var nextSnake = new SnakeController(grid, config.InitialLength);
            var nextObstacles = new ObstacleManager(grid, new System.Random(unchecked(seed ^ 0x31AC72E1)));
            var nextLetters = new LetterSpawner(grid, letterRandom, nextObstacles.Cells, nextLanguage);
            var nextWords = new WordManager(ResolveDatabase(nextLanguage), wordRandom);
            if (mode == GameMode.Levels) nextWords.SetWord(CampaignCatalog.Get(pendingCampaignLevel, nextLanguage).QuoteWords[0]);
            else nextWords.SelectNext(nextModes.MinimumWordLength, nextModes.MaximumWordLength);
            // In the first three quotes the player can collect the opening letter by moving straight.
            // It sits just past the two clear cells that give the player time to steer.
            if (mode == GameMode.Levels && pendingCampaignLevel <= 3)
            {
                Vector2Int head = nextSnake.Cells[0];
                Vector2Int direction = nextSnake.Direction;
                Vector2Int openingLetter = grid.Wrap(head + direction * 3);
                if (openingLetter != grid.Wrap(head + direction) && openingLetter != grid.Wrap(head + direction * 2)
                    && grid.IsFree(openingLetter, nextSnake.Cells, null))
                    nextLetters.AddAt(openingLetter, nextWords.NextLetter);
            }
            var reverseOpening = nextSnake.Cells[nextSnake.Length - 1] - nextSnake.Direction;
            nextObstacles.GrowTo(nextModes.ObstacleCount, nextSnake.Cells, nextLetters.Letters, nextSnake.Direction, grid.Wrap(reverseOpening));
            bool wrap = mode == GameMode.Levels || Settings.wrapWalls;
            nextLetters.EnsureWordLetters(nextWords.TargetWord, nextWords.CurrentIndex,
                DecoyCountFor(nextModes), nextSnake.Cells, nextSnake.Direction, wrap);
            // Admission follows preparation; a refused attempt retains the current session and screen.
            if (mode == GameMode.Levels && !progression.TrySpendEnergy())
            {
                ShowEnergyRefusal();
                return false;
            }
            RecordSession();
            modes = nextModes;
            sessionLanguage = nextLanguage;
            snake = nextSnake;
            obstacles = nextObstacles;
            letters = nextLetters;
            words = nextWords;
            pendingObstacles.Clear();
            board.ResetEffects();
            sessionWrap = wrap;
            sessionHard = mode != GameMode.Levels && Settings.hardDifficulty;
            scores.Reset();
            board.SetObstacles(obstacles.Cells, pendingObstacles);
            tickElapsed = 0f;
            hudElapsed = 0;
            countdownRemaining = 0f;
            wrongLetters = 0;
            attemptEarnedXp = 0;
            AttemptAssisted = false;
            LastLevelStars = 0;
            LastLevelXp = 0;
            board.Render(snake.Cells, letters.Letters, words.NextLetter, sessionHard, true);
            attemptId = Guid.NewGuid().ToString("N");
            rewardedRevive.BeginAttempt(attemptId);
            handledResultAttemptId = null;
            sessionRecorded = false;
            sessionWordsRecorded = 0;
            save.BeginGame();
            StatusMessage = IsCampaign ? L10n.Tr("Собери цитату по словам", "Build the quote word by word") : L10n.Tr("Собирай буквы по порядку", "Collect the letters in order");
            if (State == GameState.Ready) HandleState(GameState.Ready);
            else states.Set(GameState.Ready);
            return true;
        }

        private WordDatabase ResolveDatabase(GameLanguage language)
        {
            if (database != null && database.Language == language) return database;
            var localized = Resources.Load<WordDatabase>(language == GameLanguage.English ? "WordDatabaseEnglish" : "WordDatabase");
            if (localized != null && localized.Language == language) return localized;
            if (fallbackDatabase != null && fallbackDatabase.Language == language) return fallbackDatabase;
            if (fallbackDatabase != null) Destroy(fallbackDatabase);
            fallbackDatabase = WordCatalog.CreateDatabase(language);
            return fallbackDatabase;
        }

        private void ShowEnergyRefusal()
        {
            StatusMessage = RewardedEnergyPlacementEnabled
                ? L10n.Tr("Энергия закончилась. Отдохни или посмотри рекламу", "Out of energy. Take a break or watch an ad")
                : L10n.Tr("Энергия закончилась. Она восстановится со временем.", "Out of energy. It refills over time.");
            ui.ShowEnergyDepleted(pendingCampaignLevel);
            Changed?.Invoke();
        }

        public void Step()
        {
            if (State != GameState.Playing) return;
            barrierTurnRemaining = 0f;
            bool wrap = sessionWrap;
            Vector2Int destination = snake.NextCell(wrap);
            bool eating = letters.Letters.ContainsKey(destination);
            bool correct = eating && letters.Letters[destination] == words.NextLetter;
            bool grow = correct && (!IsCampaign || snake.Length < CampaignSnakeLimit);
            if (!snake.TryStep(grow, wrap, out string reason, out string failureReason, obstacles.Cells))
            {
                board.PlayPickup(snake.Cells[0], false);
                EndGame(reason, failureReason);
                return;
            }
            if (eating && letters.TryTake(destination, out char letter))
            {
                board.PlayPickup(destination, letter == words.NextLetter);
                ProcessLetter(letter);
            }

            if (State == GameState.Playing)
                letters.EnsureWordLetters(words.TargetWord, words.CurrentIndex, DecoyCountFor(modes), snake.Cells,
                    snake.PlannedDirection, sessionWrap);
            board.Render(snake.Cells, letters.Letters, words.NextLetter, sessionHard);
            if (State == GameState.Playing && snake.PlannedDirection != snake.Direction)
                board.ShowTurn(snake.PlannedDirection);
            if (State != GameState.LevelComplete && State != GameState.GameOver &&
                snake.Length >= grid.Capacity - obstacles.Cells.Count)
                EndGame(L10n.Tr("Поле заполнено! Ты собрал всю змейку.", "Board full! Your snake filled the board."));
        }

        private static int DecoyCountFor(GameModeManager mode) => Mathf.Clamp(mode.LetterCount - 1, 2, 5);

        private int DesiredObstacleCount()
        {
            if (Mode == GameMode.Levels) return modes.ObstacleCount;
            return Mathf.Min(24, modes.ObstacleCount + WordsCompleted * 2);
        }

        private void PrepareObstacles()
        {
            var existing = new HashSet<Vector2Int>(obstacles.Cells);
            obstacles.GrowTo(DesiredObstacleCount(), snake.Cells, letters.Letters, snake.PlannedDirection);
            pendingObstacles.Clear();
            foreach (var cell in obstacles.Cells)
                if (!existing.Contains(cell)) pendingObstacles.Add(cell);
            board.SetObstacles(obstacles.Cells, pendingObstacles);
        }

        private void ProcessLetter(char letter)
        {
            LetterResult result = words.EatLetter(letter, !IsCampaign);
            scores.ProcessLetter(result);
            OnLetterCollected?.Invoke(letter, result);
            OnSnakeLengthChanged?.Invoke(snake.Length);
            OnScoreChanged?.Invoke(scores.Score);
            if (result == LetterResult.Wrong)
            {
                wrongLetters++;
                StatusMessage = IsCampaign ? L10n.Tr("Не та буква. Собранные буквы сохранены", "Wrong letter. Your collected letters are kept") : L10n.Tr("Ошибка! Начни слово заново", "Wrong letter! Start the word again");
                audioManager.PlayWrongLetter();
                audioManager.VibrateWrong();
                OnWrongLetter?.Invoke();
            }
            else
            {
                progression.RecordCorrectLetter();
                StatusMessage = L10n.Tr("Верно! Продолжай собирать слово", "Correct! Keep building the word");
                audioManager.PlayCorrectLetter();
                audioManager.VibrateCorrect();
                OnCorrectLetter?.Invoke();
                if (result == LetterResult.WordCompleted)
                {
                    progression.Refresh();
                    int wordXpBefore = progression.SeasonXp;
                    bool firstWord = !save.HasCompletedFirstWord;
                    progression.RecordSessionWord(WordsCompleted, ref sessionWordsRecorded);
                    if (firstWord || Settings.wordsCompleted == 100) SyncRecords();
                    if (firstWord) OnFirstWordCompleted?.Invoke(Mode, CampaignLevel);
                    attemptEarnedXp += Mathf.Max(0, progression.SeasonXp - wordXpBefore);
                    modes.OnWordCompleted(scores.WordsCompleted);
                    audioManager.PlayWordComplete();
                    OnWordCompleted?.Invoke(words.LastCompletedWord);
                    if (IsCampaign && WordsCompleted >= LevelWordGoal) FinishCampaignLevel();
                    else
                    {
                        PrepareObstacles();
                        states.Set(GameState.WordComplete);
                    }
                }
            }
            Changed?.Invoke();
        }

        public void ContinueAfterWord()
        {
            if (State != GameState.WordComplete) return;
            pendingObstacles.Clear();
            board.SetObstacles(obstacles.Cells, pendingObstacles);
            if (IsCampaign) words.SetWord(CampaignDefinition.QuoteWords[WordsCompleted]);
            else words.SelectNext(modes.MinimumWordLength, modes.MaximumWordLength);
            letters.Reset();
            letters.EnsureWordLetters(words.TargetWord, words.CurrentIndex, DecoyCountFor(modes), snake.Cells,
                snake.Direction, sessionWrap);
            tickElapsed = 0f;
            board.Render(snake.Cells, letters.Letters, words.NextLetter, sessionHard, true);
            StatusMessage = IsCampaign ? L10n.Tr("Следующее слово цитаты", "Next word of the quote") : ObstacleCount > 0 ? L10n.Tr("Новое слово. Обходи препятствия.", "New word. Avoid the obstacles.") : L10n.Tr("Новое слово. Змейка продолжает расти", "New word. Your snake keeps growing");
            states.Set(GameState.Ready);
        }

        public void SetDirection(Vector2Int direction)
        {
            if (State == GameState.Ready)
            {
                bool accepted = WordsCompleted == 0
                    ? snake.ChooseOpeningDirection(direction)
                    : snake.QueueDirection(direction);
                if (!accepted) return;

                board.Render(snake.Cells, letters.Letters, words.NextLetter, sessionHard, true);
                states.Set(GameState.Playing);
                board.ShowTurn(snake.PlannedDirection);
            }
            else if (State == GameState.Playing)
            {
                Vector2Int previous = snake.PlannedDirection;
                if (snake.QueueDirection(direction) && snake.PlannedDirection != previous)
                    board.ShowTurn(snake.PlannedDirection);
            }
        }

        public void Pause()
        {
            if (State != GameState.Playing && State != GameState.Ready && State != GameState.Countdown) return;
            pausedFromState = State;
            states.Set(GameState.Paused);
            save?.FlushPending();
        }
        public void Resume()
        {
            if (State != GameState.Paused) return;
            if (pausedFromState == GameState.Countdown || pausedFromState == GameState.Ready)
                states.Set(pausedFromState);
            else BeginCountdown(1f, true);
        }
        public void Restart()
        {
            if (destroying || RewardedAdBusy || (interstitialAds != null && interstitialAds.IsShowing)) return;
            if (IsCampaign)
            {
                progression.Refresh();
                if (progression.Energy <= 0)
                {
                    pendingCampaignLevel = CampaignLevel;
                    ShowEnergyRefusal();
                    return;
                }
                RunResultTransition(() =>
                {
                    pendingMode = GameMode.Levels;
                    pendingCampaignLevel = CampaignLevel;
                    BeginSession(GameMode.Levels);
                });
            }
            else RunResultTransition(() => StartGame(Mode));
        }
        public void ShowMenu()
        {
            RunResultTransition(() =>
            {
                RecordSession();
                countdownRemaining = 0f;
                states.Set(GameState.MainMenu);
                board.SetVisible(false);
            });
        }

        private void EndGame(string reason, string failureReason = null)
        {
            if (State == GameState.GameOver || State == GameState.LevelComplete) return;
            bool boostAtImpact = BoostActive;
            GameMode mode = Mode;
            int level = CampaignLevel;
            StatusMessage = reason;
            RecordSession();
            interstitialAds?.RegisterCompletedRun(attemptId);
            states.Set(GameState.GameOver);
            if (failureReason != null) OnRunFailed?.Invoke(mode, level, failureReason, boostAtImpact);
            audioManager.PlayGameOver();
            audioManager.VibrateGameOver();
            OnGameOver?.Invoke();
        }

        private void BeginCountdown(float duration, bool preserveMovement = false)
        {
            countdownRemaining = duration;
            // Pause keeps the exact visual/logical phase. A revive starts a fresh cell.
            if (!preserveMovement) tickElapsed = 0f;
            states.Set(GameState.Countdown);
            Changed?.Invoke();
        }

        private void FinishCampaignLevel()
        {
            LastLevelStars = wrongLetters == 0 ? 3 : wrongLetters <= 2 ? 2 : 1;
            if (AttemptAssisted) LastLevelStars = Mathf.Min(2, LastLevelStars);
            progression.Refresh();
            int previousXp = progression.SeasonXp;
            bool accepted = progression.CompleteLevel(CampaignLevel, LastLevelStars, attemptId);
            LastLevelXp = attemptEarnedXp + (accepted ? Mathf.Max(0, progression.SeasonXp - previousXp) : 0);
            RecordSession();
            interstitialAds?.RegisterCompletedRun(attemptId);
            StatusMessage = AttemptAssisted ? L10n.Tr("Уровень пройден с продолжением", "Level completed with a continue") : L10n.Tr("Уровень пройден!", "Level complete!");
            states.Set(GameState.LevelComplete);
        }

        public void RequestRewardedEnergy()
        {
            if (CanRequestRewardedEnergy) rewardedEnergy.Request();
        }
        public bool RequestRewardedRevive()
        {
            if (!RewardedRevivePlacementEnabled || !CanRevive || RewardedAdBusy || (interstitialAds != null && interstitialAds.IsShowing)) return false;
            return rewardedRevive.Request();
        }
        public bool ResolveEditorReviveTest(RewardedEnergyOutcome outcome) => rewardedRevive.ResolveEditorTest(outcome);
        private bool IsReviveEligible(string id) => !destroying && CanRevive && attemptId == id;
        private bool GrantRevive(string id)
        {
            if (!IsReviveEligible(id) || !snake.TryRevive(obstacles.Cells, out var safetyCells)) return false;
            foreach (var cell in safetyCells) obstacles.RemoveAt(cell);
            pendingObstacles.Clear();
            letters.Reset();
            letters.EnsureWordLetters(words.TargetWord, words.CurrentIndex, DecoyCountFor(modes), snake.Cells,
                snake.Direction, sessionWrap);
            modes.EnsureTimeRemaining(15f);
            AttemptAssisted = true;
            sessionRecorded = false;
            board.ResetEffects();
            board.SetObstacles(obstacles.Cells, pendingObstacles);
            board.Render(snake.Cells, letters.Letters, words.NextLetter, sessionHard, true);
            StatusMessage = L10n.Tr("Продолжаем! Счёт и собранные буквы сохранены", "Keep going! Your score and letters are saved");
            BeginCountdown(3f);
            return true;
        }
        public void ResolveEditorRewardedTest(RewardedEnergyOutcome outcome) => rewardedEnergy.ResolveEditorTest(outcome);
        private void HandleRewardedEnergyChanged() => Changed?.Invoke();
        private void HandleRewardedAdShown() => interstitialAds?.NotifyRewardedAdShown();
        private void HandlePurchaseChanged()
        {
            cosmetics.Refresh();
            Changed?.Invoke();
        }
        private void HandleCosmeticChanged()
        {
            board.ApplyCosmetic(cosmetics.Current);
            Changed?.Invoke();
        }

        private static void SendRecords(int screen, int mask, long[] scores, string message)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<UnityEngine.AndroidJavaObject>("currentActivity");
                using var bridge = new UnityEngine.AndroidJavaClass("com.asteriagroup.play.GameApplication");
                bridge.CallStatic("records", activity, screen, mask, scores, message);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning("Play Games unavailable: " + e.GetType().Name);
            }
#endif
        }

        internal void SyncRecords(int screen = 0)
        {
            if (progression == null || save == null) return;
            int mask = (HasCompletedFirstWord ? 1 : 0) | (HasCompletedFirstQuote ? 2 : 0)
                | (HasEarnedThreeStars ? 4 : 0) | (Settings.maxSnakeLength >= 50 ? 8 : 0)
                | (Settings.wordsCompleted >= 100 ? 16 : 0);
            SendRecords(screen, mask, new long[] { ClassicHighScore, progression.TotalStars },
                L10n.Tr("Google Play Игры недоступны. Рекорды сохранены на устройстве.",
                    "Play Games unavailable. Your records are saved on this device."));
        }

        private void RecordSession()
        {
            if (sessionRecorded || save == null) return;
            sessionRecorded = true;
            cloudNext = Time.realtimeSinceStartup + 1f;
            save.RecordGame(Score, SnakeLength, WordsCompleted, Mode, sessionWordsRecorded);
            SyncRecords();
            sessionWordsRecorded = WordsCompleted;
        }

        private void HandleState(GameState state)
        {
            // Starting on a swipe retains its first turn and any further corners of that gesture.
            if (state != GameState.Playing)
            {
                if (state != GameState.Paused && state != GameState.Countdown) barrierTurnRemaining = 0f;
                input.ResetGesture();
                snake.ClearQueuedDirections();
                board.CancelTurn();
            }
            board.SetPaused(state == GameState.Paused || state == GameState.Countdown ||
                state == GameState.MainMenu || state == GameState.Tutorial);
            board.SetVisible(state != GameState.MainMenu && state != GameState.Tutorial);
            Changed?.Invoke();
        }

        public void UpdateSettings()
        {
            save.Save();
            audioManager.SettingsChanged();
            if (words != null && letters != null)
                board.Render(snake.Cells, letters.Letters, words.NextLetter, sessionHard);
            Changed?.Invoke();
        }
        public void PlayButtonClick() => audioManager.PlayButtonClick();
        private void OnApplicationPause(bool paused)
        {
            if (!paused) cloudNext = Time.realtimeSinceStartup + 2f;
            if (ui) ui.SetShopPreviewsPaused(paused);
            if (!paused) return;
            Pause();
            save?.Save();
            ReleaseUnusedAssets();
        }
        private void OnApplicationFocus(bool focused)
        {
            if (focused) RuntimeFramePacing.Apply();
            else Pause();
        }
        private void OnApplicationQuit() { RecordSession(); save?.Save(); }
        private void OnDestroy()
        {
            destroying = true;
            if (fallbackDatabase != null) Destroy(fallbackDatabase);
            RecordSession();
            save?.FlushPending();
            if (states != null) states.Changed -= HandleState;
            if (rewardedEnergy != null)
            {
                rewardedEnergy.Changed -= HandleRewardedEnergyChanged;
                rewardedEnergy.FullScreenShown -= HandleRewardedAdShown;
                rewardedEnergy.Dispose();
            }
            interstitialAds?.Dispose();
            if (purchases != null)
            {
                purchases.Changed -= HandlePurchaseChanged;
                purchases.Dispose();
            }
            if (cosmetics != null)
            {
                cosmetics.Changed -= HandleCosmeticChanged;
                cosmetics.Dispose();
            }
            if (rewardedRevive != null)
            {
                rewardedRevive.Changed -= HandleRewardedEnergyChanged;
                rewardedRevive.FullScreenShown -= HandleRewardedAdShown;
                rewardedRevive.Dispose();
            }
        }
    }
}
