using TMPro;
using UnityEngine;

namespace SnakeWords
{
    // The Editor offers explicit SDK outcomes; a device's ad is owned by the advertising SDK.
    public sealed class InterstitialAdUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text explanation;
        [SerializeField] private GameObject editorChoices;
        [SerializeField] private UnityEngine.UI.Button editorClose;
        [SerializeField] private UnityEngine.UI.Button editorError;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Card("Card", transform, .08f, .25f, .92f, .75f, sprite);
            heading = UIFactory.Label("Heading", transform, L10n.Tr("Реклама", "Advertisement"), .12f, .61f, .88f, .69f, 58, font, UIFactory.White);
            heading.fontStyle = FontStyles.Bold;
            explanation = UIFactory.Label("Explanation", transform, L10n.Tr("После рекламы продолжим.", "We'll continue after the ad."), .13f, .48f, .87f, .59f, 34, font, UIFactory.Muted);
            var choices = UIFactory.Rect("EditorResultChoices", transform, .13f, .30f, .87f, .46f);
            editorChoices = choices.gameObject;
            editorClose = UIFactory.Button("Close", choices, L10n.Tr("Закрыть тест рекламы", "Close test ad"), 0, .54f, 1, 1, font, sprite, UIFactory.Cyan, 33, true);
            editorError = UIFactory.Button("Error", choices, L10n.Tr("Ошибка показа", "Playback error"), 0, 0, 1, .44f, font, sprite, UIFactory.PanelColor, 31);
            editorChoices.SetActive(false);
        }

        public void Initialize(GameManager game)
        {
            editorClose.onClick.AddListener(() => game.ResolveEditorInterstitialTest(InterstitialAdOutcome.Closed));
            editorError.onClick.AddListener(() => game.ResolveEditorInterstitialTest(InterstitialAdOutcome.Failed));
        }

        public void Refresh(GameManager game)
        {
            var ads = game.InterstitialAds;
            bool showing = ads != null && ads.IsShowing;
            gameObject.SetActive(showing);
            if (!showing) return;
            transform.SetAsLastSibling();
            bool editorTest = Application.isEditor && ads.IsEditorTest;
            editorChoices.SetActive(editorTest);
            heading.text = editorTest ? L10n.Tr("Тест рекламы", "Ad test") : L10n.Tr("Реклама", "Advertisement");
            explanation.text = editorTest
                ? L10n.Tr("Тест в редакторе. Выберите результат показа.", "Editor test. Choose a playback outcome.")
                : L10n.Tr("После рекламы продолжим.", "We'll continue after the ad.");
        }
    }
}
