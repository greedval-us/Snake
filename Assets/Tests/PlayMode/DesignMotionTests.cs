using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class DesignMotionTests
    {
        private GameObject fixture;
        private Sprite fixtureSprite;
        private float oldTimeScale;

        [SetUp]
        public void SetUp() => oldTimeScale = Time.timeScale;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = oldTimeScale;
            if (fixture != null) Object.Destroy(fixture);
            if (fixtureSprite != null) Object.Destroy(fixtureSprite);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ScreenRevealRunsWhilePausedAndRestoresItsOriginalLayoutOnReuse()
        {
            fixture = new GameObject("Reveal fixture", typeof(RectTransform), typeof(CanvasGroup));
            fixture.SetActive(false);
            var rect = fixture.GetComponent<RectTransform>();
            var group = fixture.GetComponent<CanvasGroup>();
            Vector2 rest = new Vector2(15f, 22f);
            rect.anchoredPosition = rest;
            group.alpha = .8f;
            group.interactable = false;
            group.blocksRaycasts = false;
            var motion = fixture.AddComponent<UIScreenMotion>();
            motion.Configure(.24f, 10f);
            Time.timeScale = 0f;
            fixture.SetActive(true);
            Assert.That(group.alpha, Is.EqualTo(.28f).Within(.001f));
            yield return new WaitForSecondsRealtime(.075f);
            Assert.That(group.alpha, Is.GreaterThan(.28f));
            Assert.That(rect.anchoredPosition.y, Is.GreaterThan(rest.y - 10f));
            Assert.That(group.interactable || group.blocksRaycasts, Is.False, "Animation must preserve the screen's interaction policy.");
            fixture.SetActive(false);
            Assert.That(rect.anchoredPosition, Is.EqualTo(rest));
            Assert.That(group.alpha, Is.EqualTo(.8f));
            fixture.SetActive(true);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(rect.anchoredPosition, Is.EqualTo(rest));
            Assert.That(group.alpha, Is.EqualTo(.8f));
        }

        [UnityTest]
        public IEnumerator NumberFeedbackUsesUnscaledTimeAndCannotLeaveAReusedLabelEnlarged()
        {
            fixture = new GameObject("Score fixture", typeof(RectTransform));
            Vector3 rest = new Vector3(1.2f, .9f, 1f);
            fixture.transform.localScale = rest;
            var motion = fixture.AddComponent<UINumberPunch>();
            Time.timeScale = 0f;
            motion.Punch();
            yield return new WaitForSecondsRealtime(.06f);
            Assert.That(fixture.transform.localScale.x, Is.GreaterThan(rest.x));
            motion.Punch();
            fixture.SetActive(false);
            Assert.That(fixture.transform.localScale, Is.EqualTo(rest));
            fixture.SetActive(true);
            motion.Punch();
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(fixture.transform.localScale, Is.EqualTo(rest));
        }

        [UnityTest]
        public IEnumerator RaisedLettersFreezeWithGameplayAndReuseOneContactShadow()
        {
            fixture = new GameObject("Letter depth fixture");
            var letter = fixture.AddComponent<LetterItem>();
            var art = Resources.Load<NeonArt>("NeonArt");
            Assert.That(art, Is.Not.Null);
            letter.Build(TMP_Settings.defaultFontAsset, MakeWhiteShape());
            Vector3 cell = new Vector3(2f, 3f, 0f);
            letter.SetCell('C', cell, 1f, true);
            var tile = fixture.transform.Find("LetterFrame");
            var shadow = fixture.transform.Find("Letter contact shadow").GetComponent<SpriteRenderer>();
            Assert.That(shadow.sprite, Is.SameAs(tile.GetComponent<SpriteRenderer>().sprite));
            Assert.That(shadow.sortingOrder, Is.LessThan(tile.GetComponent<SpriteRenderer>().sortingOrder));
            int objectCount = fixture.transform.childCount;
            letter.SetAnimationPaused(true);
            Vector3 frozenScale = fixture.transform.localScale, frozenSurface = tile.localPosition;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(fixture.transform.localScale, Is.EqualTo(frozenScale));
            Assert.That(tile.localPosition, Is.EqualTo(frozenSurface));
            letter.SetAnimationPaused(false);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(.1f);
            Assert.That(fixture.transform.localScale.x, Is.GreaterThan(frozenScale.x));
            Assert.That(fixture.transform.localPosition, Is.EqualTo(cell), "Raised artwork must not move its grid coordinate.");
            for (int i = 0; i < 20; i++)
            {
                fixture.SetActive(false);
                letter.SetCell(i % 2 == 0 ? 'C' : 'D', cell, 1f, i % 2 == 0);
            }
            Assert.That(fixture.transform.childCount, Is.EqualTo(objectCount));
            Assert.That(shadow.sprite, Is.SameAs(tile.GetComponent<SpriteRenderer>().sprite));
            Assert.That(fixture.transform.localPosition, Is.EqualTo(cell));
        }

        [UnityTest]
        public IEnumerator BothKeycapStatesKeepDarkTextReadableAndTheirWarmCoolIdentityDistinct()
        {
            fixture = new GameObject("Keycap contrast fixture");
            var letter = fixture.AddComponent<LetterItem>();
            letter.Build(TMP_Settings.defaultFontAsset, MakeWhiteShape());
            letter.SetCell('C', Vector3.zero, 1f, true);
            var face = fixture.transform.Find("Letter keycap face").GetComponent<SpriteRenderer>();
            var outer = fixture.transform.Find("LetterFrame").GetComponent<SpriteRenderer>();
            var label = fixture.transform.Find("Letter").GetComponent<TextMeshPro>();
            Assert.That(face.sprite, Is.SameAs(outer.sprite));
            Assert.That(face.transform.localScale.x, Is.LessThan(1f), "The inset face must leave a visible bevel.");
            Assert.That(face.sortingOrder, Is.GreaterThan(outer.sortingOrder));
            Assert.That(label.GetComponent<MeshRenderer>().sortingOrder, Is.GreaterThan(face.sortingOrder));
            Assert.That(Contrast(label.color, face.color), Is.GreaterThan(7f));
            Color warm = outer.color;
            int objectCount = fixture.transform.childCount;
            letter.SetCell('C', Vector3.zero, 1f, false);
            Assert.That(Contrast(label.color, face.color), Is.GreaterThan(7f));
            Color.RGBToHSV(warm, out float warmHue, out _, out _);
            Color.RGBToHSV(outer.color, out float coolHue, out _, out _);
            Assert.That(Mathf.Abs(warmHue - coolHue), Is.GreaterThan(.25f), "Required and decoy borders need a visible warm/cool distinction.");
            Assert.That(fixture.transform.childCount, Is.EqualTo(objectCount), "Switching required state reuses the same cap surfaces.");
            yield return null;
        }

        private Sprite MakeWhiteShape()
        {
            var white = Texture2D.whiteTexture;
            fixtureSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), Vector2.one * .5f, white.width);
            return fixtureSprite;
        }

        private static float Contrast(Color first, Color second)
        {
            float a = Luminance(first), b = Luminance(second);
            return (Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f);
        }

        private static float Luminance(Color color)
        {
            return .2126f * Linear(color.r) + .7152f * Linear(color.g) + .0722f * Linear(color.b);
        }

        private static float Linear(float value)
        {
            return value <= .04045f ? value / 12.92f : Mathf.Pow((value + .055f) / 1.055f, 2.4f);
        }
    }
}
