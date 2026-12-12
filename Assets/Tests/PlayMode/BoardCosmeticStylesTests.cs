using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class BoardCosmeticStylesTests
    {
        const string SaveKey = "SnakeWords.Save.v1", BackupKey = "SnakeWords.Save.v1.backup";
        string oldSave, oldBackup;
        bool hadSave, hadBackup;
        BoardView board;
        GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); hadBackup = PlayerPrefs.HasKey(BackupKey);
            oldSave = PlayerPrefs.GetString(SaveKey); oldBackup = PlayerPrefs.GetString(BackupKey);
            string fixture = JsonUtility.ToJson(new SaveData
            { tutorialCompleted = true, musicEnabled = false, soundEnabled = false, vibrationEnabled = false });
            PlayerPrefs.SetString(SaveKey, fixture); PlayerPrefs.SetString(BackupKey, fixture);
            yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null;
            game = Object.FindAnyObjectByType<GameManager>(); game.enabled = false;
            board = Object.FindAnyObjectByType<BoardView>();
            game.StartGame(GameMode.Classic); game.SetDirection(Vector2Int.right);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Style board cleanup"));
            yield return SceneManager.UnloadSceneAsync(old);
            if (hadSave) PlayerPrefs.SetString(SaveKey, oldSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, oldBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save(); LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CollectingOneLetterDoesNotRespawnSurvivingTilesInDifferentPooledViews()
        {
            var letters = new Dictionary<Vector2Int, char>
            {
                { new Vector2Int(1, 1), 'A' }, { new Vector2Int(2, 1), 'B' }, { new Vector2Int(3, 1), 'C' }
            };
            board.Render(game.Snake.Cells, letters, 'B', false, true);
            yield return new WaitForSeconds(.3f);
            LetterItem surviving = null;
            foreach (var item in board.GetComponentsInChildren<LetterItem>()) if (item.Letter == 'B') surviving = item;
            Assert.That(surviving, Is.Not.Null);
            Vector3 position = surviving.transform.localPosition, scale = surviving.transform.localScale;
            letters.Remove(new Vector2Int(1, 1));
            letters.Add(new Vector2Int(4, 1), 'D');
            board.Render(game.Snake.Cells, letters, 'B', false, true);
            Assert.That(surviving.gameObject.activeSelf, Is.True);
            Assert.That(surviving.Letter, Is.EqualTo('B'));
            Assert.That(surviving.transform.localPosition, Is.EqualTo(position));
            Assert.That(surviving.transform.localScale, Is.EqualTo(scale), "A surviving tile must not replay its spawn animation.");
        }

        [UnityTest]
        public IEnumerator LargerObstacleLayoutsShowEveryBlockAndReuseTheirContactShadows()
        {
            var cells = new List<Vector2Int>();
            for (int i = 0; i < 24; i++) cells.Add(new Vector2Int(i % game.Grid.Width, i / game.Grid.Width));
            var root = board.transform.Find("Pooled board visuals");
            int objectCount = root.childCount;
            board.SetObstacles(cells, new List<Vector2Int> { cells[23] });
            for (int i = 0; i < cells.Count; i++)
            {
                var obstacle = root.Find("Stone obstacle " + i).GetComponent<SpriteRenderer>();
                var shadow = root.Find("Obstacle contact shadow " + i).GetComponent<SpriteRenderer>();
                Assert.That(obstacle.gameObject.activeSelf && shadow.gameObject.activeSelf, Is.True, i.ToString());
                Assert.That(shadow.sprite, Is.SameAs(obstacle.sprite));
                Assert.That(shadow.sortingOrder, Is.LessThan(obstacle.sortingOrder));
                Assert.That(shadow.transform.localPosition.y, Is.LessThan(obstacle.transform.localPosition.y));
            }
            board.SetObstacles(new List<Vector2Int> { cells[0] }, null);
            Assert.That(root.Find("Stone obstacle 23").gameObject.activeSelf, Is.False);
            Assert.That(root.Find("Obstacle contact shadow 23").gameObject.activeSelf, Is.False);
            for (int i = 0; i < 20; i++) board.SetObstacles(cells, null);
            Assert.That(root.childCount, Is.EqualTo(objectCount));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SwitchingStylesChangesActualFieldAndBlockersWithoutLosingTelegraph()
        {
            var cells = new List<Vector2Int> { new Vector2Int(1, 2), new Vector2Int(4, 6) };
            board.SetObstacles(cells, new List<Vector2Int> { cells[1] });
            var root = board.transform.Find("Pooled board visuals");
            var first = root.Find("Stone obstacle 0").GetComponent<SpriteRenderer>();
            var preview = root.Find("Stone obstacle 1").GetComponent<SpriteRenderer>();
            Vector3 firstPosition = first.transform.localPosition, previewPosition = preview.transform.localPosition;
            Sprite previousFloor = null;
            foreach (var definition in CosmeticCatalog.All)
            {
                var artwork = CosmeticArt.Load(definition.Id);
                Assert.That(artwork.Floor, Is.Not.Null, definition.Id);
                Assert.That(artwork.Obstacle, Is.Not.Null, definition.Id);
                board.ApplyCosmetic(definition); yield return null;
                var floor = root.Find("Cell 0").GetComponent<SpriteRenderer>();
                Assert.That(floor.sprite, Is.SameAs(artwork.Floor), definition.Id);
                if (previousFloor != null) Assert.That(floor.sprite, Is.Not.SameAs(previousFloor));
                previousFloor = floor.sprite;
                Assert.That(first.sprite, Is.SameAs(artwork.Obstacle));
                Assert.That(preview.sprite, Is.SameAs(artwork.Obstacle));
                Assert.That(first.transform.localPosition, Is.EqualTo(firstPosition));
                Assert.That(preview.transform.localPosition, Is.EqualTo(previewPosition));
                Assert.That(first.color.a, Is.EqualTo(1f));
                Assert.That(preview.color.a, Is.InRange(.45f, .8f), "The announced blocker remains translucent.");
                Assert.That(first.gameObject.activeSelf && preview.gameObject.activeSelf, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator PickupEffectsUseStyleArtworkAndReuseTheirBoundedPool()
        {
            var root = board.transform.Find("Pooled board visuals");
            var particle = root.Find("Pickup spark 0").GetComponent<SpriteRenderer>();
            board.ApplyCosmetic(CosmeticCatalog.Get("mint"));
            board.PlayPickup(new Vector2Int(5, 5), true);
            Vector3 start = particle.transform.localPosition;
            Assert.That(particle.sprite, Is.SameAs(CosmeticArt.Load("mint").Particle));
            yield return new WaitForSeconds(.12f);
            Assert.That(particle.transform.localPosition.y, Is.GreaterThan(start.y), "Gel bubbles should rise.");
            int objects = root.childCount;
            for (int i = 0; i < 90; i++) board.PlayPickup(new Vector2Int(5, 5), i % 2 == 0);
            Assert.That(root.childCount, Is.EqualTo(objects), "Repeated pickups must reuse the existing pool.");
            board.ApplyCosmetic(CosmeticCatalog.Get("origami"));
            foreach (var view in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (view.name.StartsWith("Pickup spark "))
                {
                    Assert.That(view.gameObject.activeSelf, Is.False, "Changing the material clears particles from the old style.");
                    Assert.That(view.sprite, Is.SameAs(CosmeticArt.Load("origami").Particle));
                }
            board.PlayPickup(new Vector2Int(5, 5), true);
            yield return null;
            board.ResetEffects();
            foreach (var view in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (view.name.StartsWith("Pickup spark ")) Assert.That(view.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator ShopShowsTheSameIllustrationAsItsRealStyleWithoutBlockingSelection()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(); ui.OpenShop(); yield return null;
            Canvas.ForceUpdateCanvases();
            var content = ui.transform.Find("SafeArea/Shop/Skins/Viewport/Content");
            foreach (var definition in CosmeticCatalog.All)
            {
                var row = content.Find(definition.Id);
                var slot = (RectTransform)row.Find("PreviewSlot");
                var frame = (RectTransform)slot.Find("Preview");
                var preview = frame.Find("Artwork").GetComponent<Image>();
                Assert.That(preview.sprite, Is.SameAs(CosmeticArt.Load(definition.Id).Preview));
                Assert.That(preview.preserveAspect, Is.True);
                Assert.That(frame.Find("Field").GetComponent<Image>().preserveAspect, Is.True);
                if (row.gameObject.activeInHierarchy)
                {
                    float availableSide = Mathf.Min(slot.rect.width, slot.rect.height);
                    Assert.That(availableSide, Is.GreaterThan(0));
                    Assert.That(frame.rect.width, Is.EqualTo(availableSide).Within(.1f));
                    Assert.That(frame.rect.height, Is.EqualTo(availableSide).Within(.1f));
                }
                Assert.That(preview.raycastTarget, Is.False);
                Assert.That(row.Find("Select").GetComponent<Button>(), Is.Not.Null);
                Assert.That(row.Find("Material").GetComponent<TMPro.TMP_Text>().text, Is.Not.Empty);
                Assert.That(row.GetComponent<LayoutElement>().minHeight, Is.GreaterThanOrEqualTo(300f));
            }
        }

        [UnityTest]
        public IEnumerator ShopReleasesHiddenPreviewsAndRestoresThemOnReturn()
        {
            game.ShowMenu();
            var ui = Object.FindAnyObjectByType<GameUI>();
            var frame = ui.transform.Find("SafeArea/Shop/Skins/Viewport/Content/mint/PreviewSlot/Preview");
            var preview = frame.Find("Artwork").GetComponent<Image>();
            var field = frame.Find("Field").GetComponent<Image>();
            Assert.That(preview.sprite, Is.Null);
            Assert.That(field.sprite, Is.Null);
            ui.OpenShop();
            Assert.That(preview.sprite, Is.SameAs(CosmeticArt.Load("mint").Preview));
            game.SendMessage("OnApplicationPause", true);
            Assert.That(preview.sprite, Is.Null);
            Assert.That(field.sprite, Is.Null);
            yield return Resources.UnloadUnusedAssets();
            game.SendMessage("OnApplicationPause", false);
            Assert.That(preview.sprite, Is.SameAs(CosmeticArt.Load("mint").Preview));
            Assert.That(field.sprite, Is.SameAs(CosmeticArt.Load("mint").Floor));
            ui.CloseLocalScreen();
            Assert.That(preview.sprite, Is.Null);
            Assert.That(field.sprite, Is.Null);
        }

        [UnityTest]
        public IEnumerator MainMenuIllustrationFollowsTheSelectedStyleWhileTheMenuIsHidden()
        {
            game.ShowMenu();
            var ui = Object.FindAnyObjectByType<GameUI>();
            var menu = ui.transform.Find("SafeArea/MainMenu");
            var illustration = menu.Find("SnakeIllustration").GetComponent<Image>();
            Assert.That(illustration.sprite, Is.SameAs(CosmeticArt.Load("classic").Preview));
            for (int level = 1; level <= 4; level++)
                Assert.That(game.Progression.CompleteLevel(level, 3, "menu-art-" + level), Is.True);
            ui.OpenShop();
            Assert.That(menu.gameObject.activeInHierarchy, Is.False);
            Assert.That(game.Cosmetics.Select("mint"), Is.True);
            Assert.That(illustration.sprite, Is.SameAs(CosmeticArt.Load("mint").Preview));
            Assert.That(game.Cosmetics.Select("cosmic"), Is.False);
            Assert.That(illustration.sprite, Is.SameAs(CosmeticArt.Load("mint").Preview), "A locked style must not replace the chosen illustration.");
            ui.CloseLocalScreen(); yield return null;
            Assert.That(menu.gameObject.activeInHierarchy, Is.True);
            Assert.That(illustration.sprite, Is.SameAs(CosmeticArt.Load("mint").Preview));
        }
    }
}
