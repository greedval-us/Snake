using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class UIButtonFeedbackTests
    {
        GameObject canvasObject, eventObject;
        UnityEngine.UI.Button button;
        RectTransform caption;
        UnityEngine.UI.Shadow shadow;
        Behaviour feedback;
        PointerEventData pointer;
        EventSystem events;
        float previousTimeScale;
        Vector2 captionOrigin, shadowOrigin;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            canvasObject = new GameObject("Feedback test canvas", typeof(Canvas));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            events = EventSystem.current;
            if (events == null)
            {
                eventObject = new GameObject("Feedback test events", typeof(EventSystem));
                events = eventObject.GetComponent<EventSystem>();
            }
            var root = new GameObject("Button", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            root.transform.SetParent(canvasObject.transform, false);
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(240, 100);
            button = root.GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic = root.GetComponent<UnityEngine.UI.Image>();
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            shadow = root.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectDistance = new Vector2(0, -6);
            caption = new GameObject("Caption", typeof(RectTransform)).GetComponent<RectTransform>();
            caption.SetParent(root.transform, false);
            caption.anchoredPosition = new Vector2(2, 4);
            captionOrigin = caption.anchoredPosition;
            shadowOrigin = shadow.effectDistance;
            var type = Type.GetType("SnakeWords.UIButtonFeedback, SnakeWords.Runtime");
            Assert.That(type, Is.Not.Null, "Buttons need the shared feedback component.");
            feedback = (Behaviour)type.GetMethod("Apply", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new object[] { button, shadow });
            pointer = new PointerEventData(events)
            { button = PointerEventData.InputButton.Left, pointerId = 4, position = new Vector2(100, 100) };
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = previousTimeScale;
            UnityEngine.Object.DestroyImmediate(canvasObject);
            UnityEngine.Object.DestroyImmediate(eventObject);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PressAndReleaseAnimateWhenTheGameIsPausedWithoutDelayingTheClick()
        {
            Time.timeScale = 0;
            var rect = button.GetComponent<RectTransform>();
            Vector2 originalSize = rect.sizeDelta;
            Vector3 originalScale = rect.localScale;
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(caption.anchoredPosition.y, Is.LessThan(captionOrigin.y - .5f), "The face must visibly depress at timeScale zero.");
            Assert.That(shadow.effectDistance.y, Is.GreaterThan(shadowOrigin.y), "Depressing the face reduces its apparent height.");
            Assert.That(rect.sizeDelta, Is.EqualTo(originalSize));
            Assert.That(rect.localScale, Is.EqualTo(originalScale), "The raycast rectangle must stay fixed while its artwork moves.");
            int clicks = 0;
            button.onClick.AddListener(() => clicks++);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(clicks, Is.EqualTo(1), "Visual feedback must never defer the actual Button click.");
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerExitHandler);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(Vector2.Distance(caption.anchoredPosition, captionOrigin), Is.LessThan(.02f));
            Assert.That(Vector2.Distance(shadow.effectDistance, shadowOrigin), Is.LessThan(.02f));
        }

        [UnityTest]
        public IEnumerator ChangingTheCaptionLayoutDuringAPressPreservesItsNewPosition()
        {
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(caption.anchoredPosition.y, Is.LessThan(captionOrigin.y));

            var newPosition = new Vector2(14f, -18f);
            caption.anchoredPosition = newPosition;
            feedback.GetType().GetMethod("Configure").Invoke(feedback, new object[] { button, shadow });
            Assert.That(caption.anchoredPosition, Is.EqualTo(newPosition));
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.12f);
            feedback.enabled = false;
            Assert.That(caption.anchoredPosition, Is.EqualTo(newPosition));
        }

        [UnityTest]
        public IEnumerator DisablingMidPressRestoresExactGeometryAndDoesNotReappearOnEnable()
        {
            var factory = Type.GetType("SnakeWords.UIFactory, SnakeWords.Runtime");
            factory.GetMethod("ApplyTheme", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { button.transform });
            shadowOrigin = new Vector2(0, -4);
            Assert.That(shadow.effectDistance, Is.EqualTo(shadowOrigin), "Retheming must replace the old cached shadow depth.");
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(caption.anchoredPosition, Is.Not.EqualTo(captionOrigin));
            feedback.enabled = false;
            Assert.That(caption.anchoredPosition, Is.EqualTo(captionOrigin));
            Assert.That(shadow.effectDistance, Is.EqualTo(shadowOrigin));
            feedback.enabled = true;
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(caption.anchoredPosition, Is.EqualTo(captionOrigin));
        }

        [UnityTest]
        public IEnumerator ScrollDragCancelsPressWithoutTakingTheScrollRectsDragEvents()
        {
            var scrollObject = new GameObject("Scroll parent", typeof(RectTransform), typeof(UnityEngine.UI.ScrollRect));
            scrollObject.transform.SetParent(canvasObject.transform, false);
            button.transform.SetParent(scrollObject.transform, false);
            Assert.That(ExecuteEvents.GetEventHandler<IDragHandler>(button.gameObject), Is.SameAs(scrollObject),
                "A feedback component on a shop button must not intercept its parent ScrollRect drag.");
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.12f);
            pointer.position += new Vector2(0, 60);
            pointer.dragging = true;
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(Vector2.Distance(caption.anchoredPosition, captionOrigin), Is.LessThan(.02f), "Scrolling must release the depressed face.");
            Assert.That(Vector2.Distance(shadow.effectDistance, shadowOrigin), Is.LessThan(.02f));
        }

        [UnityTest]
        public IEnumerator LosingInteractabilityClearsPressedAndHighlightedFeedback()
        {
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.12f);
            button.interactable = false;
            yield return null;
            Assert.That(caption.anchoredPosition, Is.EqualTo(captionOrigin));
            Assert.That(shadow.effectDistance, Is.EqualTo(shadowOrigin));
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(caption.anchoredPosition, Is.EqualTo(captionOrigin), "Disabled buttons cannot sink on a new pointer press.");
        }
    }
}
