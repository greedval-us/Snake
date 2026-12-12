using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class LetterStyleTests
    {
        private GameObject owner;
        private Sprite shape;
        private LetterItem letter;
        private SpriteRenderer frame, face;
        private TextMeshPro label;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            owner = new GameObject("Styled letter fixture");
            letter = owner.AddComponent<LetterItem>();
            Texture2D texture = Texture2D.whiteTexture;
            shape = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, texture.width);
            letter.Build(TMP_Settings.defaultFontAsset, shape);
            frame = owner.transform.Find("LetterFrame").GetComponent<SpriteRenderer>();
            face = owner.transform.Find("Letter keycap face").GetComponent<SpriteRenderer>();
            label = owner.transform.Find("Letter").GetComponent<TextMeshPro>();
            letter.SetCell('W', Vector3.zero, 1f, false);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = previousTimeScale;
            Object.Destroy(owner);
            Object.Destroy(shape);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void EveryStyleKeepsReadableInkAndTheSameGoldTargetWithoutAllocatingNewSurfaces()
        {
            int surfaces = owner.transform.childCount;
            Material shared = frame.sharedMaterial;
            var palettes = new HashSet<Color>();
            Color targetFrame = default, targetFace = default;
            foreach (CosmeticDefinition style in CosmeticCatalog.All)
            {
                letter.ApplyCosmetic(style);
                letter.SetCell('W', Vector3.zero, 1f, false);
                palettes.Add(face.color);
                Assert.That(Contrast(label.color, face.color), Is.GreaterThan(7f), style.Id + " neutral letter");
                Color neutral = frame.color;
                letter.SetCell('W', Vector3.zero, 1f, true);
                Assert.That(Contrast(label.color, face.color), Is.GreaterThan(7f), style.Id + " target letter");
                Color.RGBToHSV(neutral, out float neutralHue, out _, out _);
                Color.RGBToHSV(frame.color, out float targetHue, out _, out _);
                Assert.That(targetHue, Is.InRange(.07f, .16f), "The required letter keeps its gold cue.");
                Assert.That(Mathf.Abs(neutralHue - targetHue), Is.GreaterThan(.25f), style.Id + " target must stand apart");
                if (style == CosmeticCatalog.Classic)
                {
                    targetFrame = frame.color;
                    targetFace = face.color;
                }
                else
                {
                    Assert.That(frame.color, Is.EqualTo(targetFrame));
                    Assert.That(face.color, Is.EqualTo(targetFace));
                }
                Assert.That(owner.transform.childCount, Is.EqualTo(surfaces));
                Assert.That(frame.sharedMaterial, Is.SameAs(shared));
            }
            Assert.That(palettes.Count, Is.EqualTo(CosmeticCatalog.All.Count), "Each board material also reaches its letter caps.");
        }

        [UnityTest]
        public IEnumerator StyleChangesPreservePausedPoseAndSurvivePoolReuse()
        {
            yield return new WaitForSeconds(.3f);
            letter.SetAnimationPaused(true);
            Vector3 pose = owner.transform.localScale;
            Vector3 location = owner.transform.localPosition;
            letter.ApplyCosmetic(CosmeticCatalog.Get("mint"));
            Color mint = face.color;
            letter.ApplyCosmetic(CosmeticCatalog.Get("sunset"));
            Assert.That(face.color, Is.Not.EqualTo(mint));
            Color dragon = face.color;
            yield return null;
            Assert.That(owner.transform.localScale, Is.EqualTo(pose), "A palette change must not replay spawn motion.");
            Assert.That(owner.transform.localPosition, Is.EqualTo(location));
            owner.SetActive(false);
            letter.SetCell('M', Vector3.right, 1f, true);
            letter.SetCell('M', Vector3.right, 1f, false);
            Assert.That(face.color, Is.EqualTo(dragon), "Recycled tiles retain the selected material palette.");
            Assert.That(owner.transform.localPosition, Is.EqualTo(Vector3.right));
        }

        [UnityTest]
        public IEnumerator EnlargedCapsKeepAClearGapThroughoutTheirPopAndPulse()
        {
            letter.SetCell('W', Vector3.zero, 1f, true);
            float until = Time.time + .4f;
            do
            {
                Assert.That(frame.bounds.size.x, Is.LessThan(1f), "Adjacent letter caps must never touch.");
                yield return null;
            } while (Time.time < until);
            Assert.That(frame.bounds.size.x, Is.GreaterThan(.9f), "A settled tile should use its available cell area.");
            Assert.That(Contrast(label.color, face.color), Is.GreaterThan(7f));
        }

        private static float Contrast(Color a, Color b)
        {
            float first = Luminance(a), second = Luminance(b);
            return (Mathf.Max(first, second) + .05f) / (Mathf.Min(first, second) + .05f);
        }

        private static float Luminance(Color color) =>
            .2126f * Linear(color.r) + .7152f * Linear(color.g) + .0722f * Linear(color.b);

        private static float Linear(float value) =>
            value <= .04045f ? value / 12.92f : Mathf.Pow((value + .055f) / 1.055f, 2.4f);
    }
}
