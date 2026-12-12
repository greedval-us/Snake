#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class CommerceFlowTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = "SnakeWords.Save.v1.backup";
        const string NeonButton = "Shop/Skins/Viewport/Content/neon/Select";
        bool hadSave, hadBackup;
        string previousSave, previousBackup;
        GameManager game;
        GameUI ui;
        double now;
        ReadyInterstitialProvider ads;

        // Only the external SDK is substituted. Actual shop buttons, entitlements,
        // completed runs, navigation and saved selections all use the real game.
        sealed class ReadyInterstitialProvider : IInterstitialAdProvider
        {
            bool disposed;
            public int ShowCalls { get; private set; }
            public bool IsReady => !disposed;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready interstitial SDK fixture";
            public event Action<string> Shown;
            public event Action<string, InterstitialAdOutcome> Finished;

            public bool TryShow(string requestId)
            {
                if (disposed) return false;
                ShowCalls++;
                Shown?.Invoke(requestId);
                Finished?.Invoke(requestId, InterstitialAdOutcome.Closed);
                return true;
            }

            public void Dispose() { disposed = true; Shown = null; Finished = null; }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey); previousBackup = PlayerPrefs.GetString(BackupKey);
            string fixture = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, soundEnabled = false, musicEnabled = false,
                vibrationEnabled = false, wrapWalls = false
            });
            PlayerPrefs.SetString(SaveKey, fixture); PlayerPrefs.SetString(BackupKey, fixture);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            BindScene();
            game.ConfigurePurchaseProvider(new EditorSimulatedPurchaseProvider());
            ads = new ReadyInterstitialProvider();
            now = 0;
            game.ConfigureInterstitialAds(ads, () => now);
            now = 180; // Beyond the initial grace period; the third completed run is eligible.
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Commerce flow cleanup"));
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator FreeBuildKeepsOwnedAndEarnedStylesAndHidesPurchaseControls()
        {
            DisableMonetization();
            for (int level = 1; level <= 4; level++)
                Assert.That(game.Progression.CompleteLevel(level, 3, "free-shop-" + level), Is.True);

            Click("MainMenu/Shop");
            Assert.That(Find("Shop/RemoveAdsCard").gameObject.activeInHierarchy, Is.False);
            Assert.That(Find("Shop/Restore").gameObject.activeInHierarchy, Is.False);
            Assert.That(Find(NeonButton).gameObject.activeInHierarchy, Is.False);
            Click("Shop/Skins/Viewport/Content/mint/Select");
            Assert.That(game.Cosmetics.Current.Id, Is.EqualTo("mint"));

            game.Settings.commerce.ownedProductIds.Add(CosmeticCatalog.NeonProductId);
            game.UpdateSettings();
            Click(NeonButton);
            Assert.That(game.Cosmetics.Current.Id, Is.EqualTo("neon"));

            Click("Shop/Back");
            AssertVisible("MainMenu");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreeBuildKeepsEnergyTimerAndResultNavigation()
        {
            DisableMonetization();
            for (int i = 0; i < ProgressionService.EnergyCap; i++)
                Assert.That(game.Progression.TrySpendEnergy(), Is.True);

            Click("MainMenu/Campaign");
            Click("Campaign/Start");
            AssertVisible("Energy/Timer");
            Assert.That(Find("Energy/Rewarded").gameObject.activeInHierarchy, Is.False);
            Assert.That(Find("Energy/EditorResultChoices").gameObject.activeInHierarchy, Is.False);
            Click("Energy/Close");
            Click("Campaign/Back");

            Click("MainMenu/Play");
            game.SetDirection(Vector2Int.right);
            for (int step = 0; step < game.Grid.Capacity && game.State == GameState.Playing; step++)
            {
                game.Letters.Reset();
                game.Step();
            }
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(Find("GameOver/RewardedRevive").gameObject.activeInHierarchy, Is.False);
            Assert.That(Find("GameOver/ReviveStatus").gameObject.activeInHierarchy, Is.False);
            Click("GameOver/MainMenu");
            AssertVisible("MainMenu");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ConfirmedRemoveAdsDisablesEligibleShowsImmediatelyAndKeepsResultNavigationUsable()
        {
            Click("MainMenu/Shop");
            Click("Shop/RemoveAdsCard/Buy");
            Assert.That(game.Purchases.IsOwned(PurchaseCatalog.RemoveAdsProductId), Is.False);
            AssertVisible("Shop/EditorPurchase");
            Click("Shop/EditorPurchase/Success");
            Assert.That(game.Purchases.IsOwned(PurchaseCatalog.RemoveAdsProductId), Is.True);
            Assert.That(Find("Shop/RemoveAdsCard/Buy").GetComponent<Button>().interactable, Is.False);
            Click("Shop/Back");

            for (int run = 0; run < 3; run++)
            {
                game.StartGame(GameMode.Classic);
                Assert.That(game.State, Is.EqualTo(GameState.Ready));
                game.SetDirection(Vector2Int.right);
                for (int step = 0; step < game.Grid.Capacity && game.State == GameState.Playing; step++)
                {
                    game.Letters.Reset();
                    game.Step();
                }
                Assert.That(game.State, Is.EqualTo(GameState.GameOver));
                Click("GameOver/MainMenu");
                Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            }
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(3));
            Assert.That(game.InterstitialAds.CompletedRunsSinceAd, Is.EqualTo(3));
            Assert.That(ads.IsReady, Is.True);
            Assert.That(ads.ShowCalls, Is.Zero, "A purchase made after SDK initialization must take effect without restarting.");
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            var reloaded = new SaveManager();
            Assert.That(reloaded.Data.commerce.removeAds, Is.True);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CancelFailureAndDeferredPurchasesGrantNothingAndShopBackRemainsUsable()
        {
            string[] outcomes = { "Cancel", "Error", "Deferred" };
            PurchaseState[] states = { PurchaseState.Cancelled, PurchaseState.Failed, PurchaseState.Deferred };
            for (int index = 0; index < outcomes.Length; index++)
            {
                Click("MainMenu/Shop");
                if (index == 0) Click("Shop/RemoveAdsCard/Buy");
                else { ScrollToNeon(); Click(NeonButton); }
                AssertVisible("Shop/EditorPurchase");
                Click("Shop/EditorPurchase/" + outcomes[index]);
                Assert.That(game.Purchases.State, Is.EqualTo(states[index]));
                Assert.That(game.Purchases.IsOwned(PurchaseCatalog.RemoveAdsProductId), Is.False);
                Assert.That(game.Cosmetics.IsUnlocked("neon"), Is.False);
                Assert.That(game.Cosmetics.Current.Id, Is.EqualTo("classic"));
                Assert.That(Find("Shop/EditorPurchase").gameObject.activeSelf, Is.False,
                    "A deferred payment must release the screen while store approval is pending.");
                Click("Shop/Back");
                AssertVisible("MainMenu");
                Assert.That(Find("Shop").gameObject.activeSelf, Is.False);
            }
            var reloaded = new SaveManager();
            Assert.That(reloaded.Data.commerce.removeAds, Is.False);
            Assert.That(reloaded.Data.commerce.ownedProductIds, Is.Empty);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ConfirmedPremiumCanBeSelectedAndReloadedWithMatchingHeadBodyAndTailArt()
        {
            Click("MainMenu/Shop");
            ScrollToNeon();
            Click(NeonButton);
            Assert.That(game.Cosmetics.IsUnlocked("neon"), Is.False);
            Click("Shop/EditorPurchase/Success");
            Assert.That(game.Cosmetics.IsUnlocked("neon"), Is.True);
            Assert.That(game.Cosmetics.Current.Id, Is.EqualTo("classic"), "Purchasing must leave the current selection to the player.");
            Click(NeonButton);
            Assert.That(game.Cosmetics.Current.Id, Is.EqualTo("neon"));
            Click("Shop/Back");

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            BindScene();
            Assert.That(game.Cosmetics.IsUnlocked("neon"), Is.True);
            Assert.That(game.Cosmetics.Current.Id, Is.EqualTo("neon"));
            Assert.That(game.Settings.commerce.selectedCosmeticId, Is.EqualTo("neon"));
            Assert.That(game.StartLevel(1), Is.True);
            var ribbon = UnityEngine.Object.FindAnyObjectByType<SnakeRibbon>();
            Assert.That(ribbon, Is.Not.Null);
            Material body = ribbon.GetComponent<MeshRenderer>().sharedMaterial;
            Material head = ribbon.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
            Assert.That(head, Is.SameAs(body), "The head and the ribbon through the tail must use the selected art together.");
            var art = CosmeticArt.Load("neon");
            Assert.That(art, Is.Not.Null);
            Assert.That(body.mainTexture, Is.SameAs(art.Atlas));
            Assert.That(body.color, Is.EqualTo(Color.white), "The authored material colors must survive the purchase and reload.");
            Assert.That(ribbon.GeneratedMesh.vertexCount, Is.GreaterThan(0));
            Assert.That(ribbon.GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(1), "The tail belongs to the body mesh.");
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        void BindScene()
        {
            game = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
            Assert.That(game, Is.Not.Null); Assert.That(ui, Is.Not.Null);
            game.enabled = false;
        }

        void DisableMonetization()
        {
            typeof(GameManager).GetProperty("MonetizationEnabled").SetValue(game, false);
        }

        Transform Find(string path)
        {
            Transform target = ui.transform.Find("SafeArea/" + path);
            Assert.That(target, Is.Not.Null, path);
            return target;
        }

        void AssertVisible(string path) => Assert.That(Find(path).gameObject.activeInHierarchy, Is.True, path);

        void Click(string path)
        {
            AssertVisible(path);
            var button = Find(path).GetComponent<Button>();
            Assert.That(button, Is.Not.Null, path);
            Assert.That(button.interactable, Is.True, path);
            button.onClick.Invoke();
        }

        void ScrollToNeon()
        {
            Canvas.ForceUpdateCanvases();
            var scroll = Find("Shop/Skins").GetComponent<ScrollRect>();
            scroll.verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
        }
    }
}
#endif
