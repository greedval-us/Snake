using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class MovementClockTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private string previousSave, previousBackup;
        private bool hadSave, hadBackup;
        private float previousTimeScale;
        private GameManager game;
        private SnakeRibbon ribbon;
        private SnakeInput input;
        private float size;
        private static readonly MethodInfo Animate = typeof(SnakeRibbon).GetMethod(
            "AdvanceAnimation", BindingFlags.Instance | BindingFlags.NonPublic);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            string save = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, musicEnabled = false, soundEnabled = false,
                vibrationEnabled = false, controlType = 1, wrapWalls = true
            });
            PlayerPrefs.SetString(SaveKey, save);
            PlayerPrefs.SetString(BackupKey, save);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            input = Object.FindAnyObjectByType<SnakeInput>();
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            ribbon = Object.FindAnyObjectByType<SnakeRibbon>();
            Assert.That(ribbon, Is.Not.Null);
            size = Vector3.Distance(ribbon.DisplayPoints[1], ribbon.DisplayPoints[2]);
            // The normal GameManager remains enabled: the renderer follows its clock.
            // All samples below run synchronously, so no player-loop update intervenes.
            Advance(game.ActiveTickInterval);
            Advance(game.ActiveTickInterval);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = previousTimeScale;
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Movement clock cleanup"));
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void UnevenFramesKeepStraightTravelAtTheLogicalSpeed()
        {
            float tick = game.ActiveTickInterval;
            float[] frames = { .019f, .027f, .011f, .040f, .016f, .033f, .009f };
            for (int frame = 0; frame < 20; frame++)
            {
                float delta = frames[frame % frames.Length];
                Vector3 before = ribbon.DisplayPoints[0];
                Advance(delta);
                Assert.That(ribbon.DisplayPoints[0].x - before.x,
                    Is.EqualTo(size * delta / tick).Within(size * .0001f),
                    "Straight speed changed when frame " + frame + " crossed a logical cell boundary.");
                Assert.That(ribbon.DisplayPoints[0].y, Is.EqualTo(before.y).Within(size * .0001f));
            }
        }

        [Test]
        public void AnimationConsumesEachLogicalFrameOnlyOnce()
        {
            // Cross a boundary with a small remainder so both the old and new
            // implementations have an unfinished animation, rather than an idle pose.
            Advance(game.ActiveTickInterval * .9f);
            Advance(game.ActiveTickInterval * .2f);
            Vector3 position = ribbon.DisplayPoints[0];
            Animate.Invoke(ribbon, new object[] { .15f });
            Animate.Invoke(ribbon, new object[] { .15f });
            Assert.That(ribbon.DisplayPoints[0], Is.EqualTo(position),
                "Rendering again without advancing gameplay must not count the frame twice.");
        }

        [Test]
        public void HoldingAndReleasingBoostKeepsTheCurrentPhaseContinuous()
        {
            float tick = game.ActiveTickInterval;
            Advance(tick * .23f);
            Vector3 before = ribbon.DisplayPoints[0];
            input.SetPadHeld(73, true);
            Assert.That(game.ActiveTickInterval, Is.EqualTo(tick * .5f));
            Animate.Invoke(ribbon, new object[] { 0f });
            Assert.That(ribbon.DisplayPoints[0], Is.EqualTo(before));
            Advance(tick * .31f);
            Assert.That(ribbon.DisplayPoints[0].x - before.x, Is.EqualTo(size * .62f).Within(size * .0001f));
            before = ribbon.DisplayPoints[0];
            input.SetPadHeld(73, false);
            Advance(tick * .29f);
            Assert.That(ribbon.DisplayPoints[0].x - before.x, Is.EqualTo(size * .29f).Within(size * .0001f));
        }

        [Test]
        public void PresentationTimeScaleCannotDelayTheGameplayClock()
        {
            Time.timeScale = .25f;
            Vector3 before = ribbon.DisplayPoints[0];
            float delta = game.ActiveTickInterval * .38f;
            game.Letters.Reset();
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.AdvanceClock(delta);
            // A scaled animation delta must not override the driver's unscaled clock.
            Animate.Invoke(ribbon, new object[] { delta * Time.timeScale });
            Assert.That(ribbon.DisplayPoints[0].x - before.x, Is.EqualTo(size * .38f).Within(size * .0001f));
        }

        [Test]
        public void PauseAndResumeKeepTheMidCellPhaseWithoutAnIdleGap()
        {
            float tick = game.ActiveTickInterval;
            Advance(tick * .7f);
            Vector3 frozen = ribbon.DisplayPoints[0];
            game.Pause();
            game.AdvanceClock(2f);
            Animate.Invoke(ribbon, new object[] { 2f });
            Assert.That(ribbon.DisplayPoints[0], Is.EqualTo(frozen));
            game.Resume();
            Assert.That(game.State, Is.EqualTo(GameState.Countdown));
            game.AdvanceClock(1f);
            Animate.Invoke(ribbon, new object[] { 1f });
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(ribbon.DisplayPoints[0], Is.EqualTo(frozen));
            for (int frame = 0; frame < 12; frame++)
            {
                Vector3 before = ribbon.DisplayPoints[0];
                Advance(tick * .06f);
                Assert.That(ribbon.DisplayPoints[0].x - before.x,
                    Is.EqualTo(size * .06f).Within(size * .0001f),
                    "The resumed snake stopped before its next logical boundary.");
            }
        }

        [Test]
        public void PausingATurnPreviewReturnsToTheCommittedPathAfterTheCountdown()
        {
            float tick = game.ActiveTickInterval;
            Advance(tick * .35f);
            float row = ribbon.DisplayPoints[0].y;
            game.SetDirection(Vector2Int.up);
            Advance(tick * .25f);
            Assert.That(ribbon.DisplayPoints[0].y, Is.GreaterThan(row));
            game.Pause();
            Vector3 frozen = ribbon.DisplayPoints[0];
            game.Resume();
            game.AdvanceClock(1f);
            Assert.That(ribbon.DisplayPoints[0], Is.EqualTo(frozen));
            Advance(tick * .4f);
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.right), "Pause clears uncommitted input.");
            Assert.That(ribbon.DisplayPoints[0].y, Is.EqualTo(row).Within(size * .001f),
                "Canceling a preview must not strand the head off the committed path.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TurnAtTheLastSafeCellEscapesOnTheNextFrame(bool solidWall)
        {
            Vector2Int corner = ApproachBarrier(solidWall);
            input.SetPadHeld(73, !solidWall);
            float tick = game.ActiveTickInterval;
            Vector3 before = ribbon.DisplayPoints[0];
            game.AdvanceClock(tick);
            Animate.Invoke(ribbon, new object[] { tick });
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(ribbon.DisplayPoints[0].x, Is.EqualTo(before.x + size).Within(size * .001f));

            game.AdvanceClock(.115f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(corner));
            input.SubmitDirection(Vector2Int.up);
            game.AdvanceClock(.001f);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(corner + Vector2Int.up));

            // Waiting against the barrier must not consume time from the next safe step.
            game.Letters.Reset();
            game.AdvanceClock(tick - .01f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(corner + Vector2Int.up));
            game.AdvanceClock(.02f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(corner + Vector2Int.up * 2));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnavoidedBarrierEndsTheRunOnceAfterTheTurnWindow(bool solidWall)
        {
            Vector2Int corner = ApproachBarrier(solidWall);
            int gameOvers = 0;
            string failureReason = null;
            game.OnGameOver += () => gameOvers++;
            game.OnRunFailed += (mode, level, reason, boost) => failureReason = reason;
            game.AdvanceClock(game.ActiveTickInterval);
            game.AdvanceClock(.09f);
            if (solidWall) input.SubmitDirection(Vector2Int.left);
            game.AdvanceClock(.025f);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            game.AdvanceClock(.01f);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.StatusMessage, Is.EqualTo(solidWall
                ? L10n.Tr("Столкновение со стеной", "You hit a wall")
                : L10n.Tr("Столкновение с препятствием", "You hit an obstacle")));
            input.SubmitDirection(Vector2Int.up);
            game.AdvanceClock(1f);
            Assert.That(gameOvers, Is.EqualTo(1));
            Assert.That(failureReason, Is.EqualTo(solidWall ? "wall" : "obstacle"));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(corner));
        }

        [Test]
        public void PauseAndResumePreserveTheRemainingTurnWindow()
        {
            ApproachBarrier(false);
            game.AdvanceClock(game.ActiveTickInterval);
            game.AdvanceClock(.08f);
            game.Pause();
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            game.AdvanceClock(2f);
            game.Resume();
            game.AdvanceClock(1f);
            game.AdvanceClock(.035f);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            game.AdvanceClock(.01f);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
        }

        [Test]
        public void UnblockedWrapCrossesTheEdgeOnTheScheduledStep()
        {
            AdvanceToRightEdge();
            Vector2Int edge = game.Snake.Cells[0];
            Advance(game.ActiveTickInterval);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(new Vector2Int(0, edge.y)));
        }

        private Vector2Int ApproachBarrier(bool solidWall)
        {
            if (solidWall)
            {
                game.Settings.wrapWalls = false;
                game.StartGame(GameMode.Classic);
                input.SubmitDirection(Vector2Int.right);
                AdvanceToRightEdge();
            }
            else
            {
                var obstacles = (HashSet<Vector2Int>)game.ObstacleCells;
                obstacles.Clear();
                obstacles.Add(game.Snake.Cells[0] + Vector2Int.right);
            }
            game.Letters.Reset();
            return game.Snake.Cells[0];
        }

        private void AdvanceToRightEdge()
        {
            int distance = game.Grid.Width - 1 - game.Snake.Cells[0].x;
            for (int i = 0; i < distance; i++) Advance(game.ActiveTickInterval);
            Assert.That(game.Snake.Cells[0].x, Is.EqualTo(game.Grid.Width - 1));
        }

        private void Advance(float delta)
        {
            game.Letters.Reset();
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.AdvanceClock(delta);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Animate.Invoke(ribbon, new object[] { delta });
        }
    }
}
