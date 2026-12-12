using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class ShopUI : MonoBehaviour
    {
        [SerializeField] TMP_Text stars, adStatus, status;
        [SerializeField] Button removeAds, restore, back;
        [SerializeField] Button[] selectSkin;
        [SerializeField] TMP_Text[] skinState;
        [SerializeField] TMP_Text[] skinTitles, skinDescriptions;
        [SerializeField] GameObject editorChoice;
        [SerializeField] Button editorSuccess, editorCancel, editorDeferred, editorError;
        const float SkinRowHeight = 492;
        static readonly Color ButtonSurface = new Color32(35, 57, 74, 255);
        UnityEngine.UI.Image[] skinRows, selectedAccents;
        GameManager game;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Heading(transform, L10n.Tr("Магазин и облики", "Shop and styles"), L10n.Tr("Красота без преимуществ в игре", "A fresh look, the same fair game"), font);
            stars = UIFactory.Label("Stars", transform, "", .08f, .757f, .92f, .805f, 31, font, UIFactory.Cyan);
            var card = UIFactory.Card("RemoveAdsCard", transform, .07f, .568f, .93f, .745f, sprite);
            UIFactory.Label("Title", card, L10n.Tr("Без рекламы", "Remove ads"), .055f, .70f, .945f, .95f, 38, font, UIFactory.White, TextAlignmentOptions.Left);
            adStatus = UIFactory.Label("Description", card, L10n.Tr("Обязательные показы отключаются навсегда. Бонусные видео — по желанию.", "Remove forced ads forever. Reward videos stay optional."), .055f, .35f, .945f, .70f, 27, font, UIFactory.Muted, TextAlignmentOptions.Left);
            removeAds = UIFactory.Button("Buy", card, L10n.Tr("Недоступно", "Unavailable"), .055f, .055f, .945f, .325f, font, sprite, UIFactory.Cyan, 30, true);
            UIFactory.Label("SkinsHeading", transform, L10n.Tr("Облики змейки и поля", "Snake and board styles"), .08f, .520f, .92f, .561f, 32, font, UIFactory.White, TextAlignmentOptions.Left);
            RectTransform content;
            UIFactory.ScrollList("Skins", transform, .07f, .228f, .93f, .511f, out content);
            int count = CosmeticCatalog.All.Count;
            selectSkin = new Button[count]; skinState = new TMP_Text[count];
            skinTitles = new TMP_Text[count]; skinDescriptions = new TMP_Text[count];
            for (int i = 0; i < count; i++)
            {
                var definition = CosmeticCatalog.All[i];
                var row = UIFactory.ListRow(definition.Id, content, SkinRowHeight, sprite);
                var preview = UIFactory.Panel("Preview", row, 0, 0, 1, 1, definition.FrameColor, sprite);
                UIFactory.Artwork("Field", preview, null, .025f, .025f, .975f, .975f, Color.white);
                UIFactory.Artwork("Artwork", preview, null,
                    .035f, .035f, .965f, .965f, Color.white);
                skinTitles[i] = UIFactory.Label("Title", row, definition.Title, .31f, .78f, .96f, .96f, 35, font, UIFactory.White, TextAlignmentOptions.Left);
                skinDescriptions[i] = UIFactory.Label("Material", row, definition.Description, .31f, .53f, .96f, .77f, 25, font, UIFactory.Muted, TextAlignmentOptions.Left);
                skinState[i] = UIFactory.Label("State", row, "", .31f, .39f, .96f, .53f, 23, font, UIFactory.Cyan, TextAlignmentOptions.Left);
                selectSkin[i] = UIFactory.Button("Select", row, L10n.Tr("Выбрать", "Select"), .31f, .06f, .96f, .37f, font, sprite, UIFactory.PanelColor, 29);
            }
            status = UIFactory.Label("Status", transform, "", .08f, .142f, .92f, .218f, 27, font, UIFactory.Muted);
            restore = UIFactory.Button("Restore", transform, L10n.Tr("Восстановить покупки", "Restore purchases"), .07f, .066f, .65f, .132f, font, sprite, UIFactory.PanelColor, 29);
            back = UIFactory.Button("Back", transform, L10n.Tr("Назад", "Back"), .68f, .066f, .93f, .132f, font, sprite, UIFactory.PanelColor, 31);
            var choice = UIFactory.Screen("EditorPurchase", transform, font, sprite, true);
            editorChoice = choice.gameObject;
            UIFactory.Card("Card", choice, .07f, .22f, .93f, .80f, sprite);
            UIFactory.Label("Title", choice, L10n.Tr("Тест покупки", "Purchase test"), .12f, .675f, .88f, .75f, 53, font, UIFactory.White);
            UIFactory.Label("Explanation", choice, L10n.Tr("Только редактор. Деньги не списываются.", "Editor only. No real charge."), .12f, .59f, .88f, .67f, 30, font, UIFactory.Muted);
            editorSuccess = UIFactory.Button("Success", choice, L10n.Tr("Подтвердить покупку", "Confirm purchase"), .13f, .495f, .87f, .565f, font, sprite, UIFactory.Cyan, 33, true);
            editorCancel = UIFactory.Button("Cancel", choice, L10n.Tr("Отменить", "Cancel"), .13f, .405f, .87f, .475f, font, sprite, UIFactory.PanelColor, 33);
            editorDeferred = UIFactory.Button("Deferred", choice, L10n.Tr("Ожидание подтверждения", "Await confirmation"), .13f, .315f, .87f, .385f, font, sprite, UIFactory.PanelColor, 30);
            editorError = UIFactory.Button("Error", choice, L10n.Tr("Ошибка оплаты", "Payment error"), .13f, .235f, .87f, .295f, font, sprite, UIFactory.PanelColor, 30);
            editorChoice.SetActive(false);
            UIFactory.PolishScreenHeader(transform);
            ApplyVisualStyle();
        }

        public void Initialize(GameUI ui, GameManager manager)
        {
            game = manager;
            UIFactory.PolishScreenHeader(transform);
            ApplyVisualStyle();
            removeAds.onClick.AddListener(() => { game.PlayButtonClick(); game.Purchases.Buy(PurchaseCatalog.RemoveAdsProductId); });
            restore.onClick.AddListener(() => { game.PlayButtonClick(); game.Purchases.RestorePurchases(); });
            back.onClick.AddListener(ui.CloseLocalScreen);
            for (int i = 0; i < selectSkin.Length; i++)
            {
                string id = CosmeticCatalog.All[i].Id;
                selectSkin[i].onClick.AddListener(() =>
                {
                    game.PlayButtonClick(); var definition = CosmeticCatalog.Get(id);
                    if (game.Cosmetics.IsUnlocked(id)) game.Cosmetics.Select(id);
                    else if (definition.IsPremium) game.Purchases.Buy(definition.ProductId);
                });
            }
            editorSuccess.onClick.AddListener(() => game.Purchases.ResolveEditorTest(PurchaseTestOutcome.Success));
            editorCancel.onClick.AddListener(() => game.Purchases.ResolveEditorTest(PurchaseTestOutcome.Cancelled));
            editorDeferred.onClick.AddListener(() => game.Purchases.ResolveEditorTest(PurchaseTestOutcome.Deferred));
            editorError.onClick.AddListener(() => game.Purchases.ResolveEditorTest(PurchaseTestOutcome.Failed));
        }

        void OnEnable() => SetPreviewsVisible(true);
        void OnDisable() => SetPreviewsVisible(false);

        internal void SetPreviewsVisible(bool visible)
        {
            if (selectSkin == null) return;
            foreach (var button in selectSkin)
            {
                if (!button) continue;
                var row = button.transform.parent;
                var frame = row.Find("PreviewSlot/Preview") ?? row.Find("Preview");
                if (!frame) continue;
                var art = visible ? CosmeticArt.Load(row.name) : null;
                var field = frame.Find("Field");
                if (field) SetPreview(field.GetComponent<Image>(), art ? art.Floor : null);
                var artwork = frame.Find("Artwork");
                if (artwork) SetPreview(artwork.GetComponent<Image>(), art ? art.Preview : null);
            }
        }

        static void SetPreview(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        void ApplyVisualStyle()
        {
            SetRect(stars.transform, .08f, .762f, .92f, .810f);
            StyleLabel(stars, 36, UIFactory.Cyan, TextAlignmentOptions.Left, true);

            var card = transform.Find("RemoveAdsCard");
            SetRect(card, .07f, .560f, .93f, .750f);
            StyleSurface(card, UIFactory.PanelColor);
            StyleChildLabel(card, "Title", .055f, .755f, .945f, .95f, 39, UIFactory.White, true);
            SetRect(adStatus.transform, .055f, .420f, .945f, .745f);
            StyleLabel(adStatus, 38, UIFactory.Muted, TextAlignmentOptions.Left);
            SetRect(removeAds.transform, .055f, .055f, .945f, .410f);
            StyleButton(removeAds, UIFactory.Cyan, UIFactory.Background, 36);

            StyleChildLabel(transform, "SkinsHeading", .08f, .511f, .92f, .553f, 33, UIFactory.White, true);
            var scroll = transform.Find("Skins");
            SetRect(scroll, .07f, .228f, .93f, .500f);
            var content = scroll != null ? scroll.Find("Viewport/Content") : null;
            if (content != null && content.TryGetComponent<UnityEngine.UI.VerticalLayoutGroup>(out var layout))
            {
                layout.padding = new RectOffset(8, 8, 8, 8);
                layout.spacing = 20;
            }

            skinRows = new UnityEngine.UI.Image[selectSkin.Length];
            selectedAccents = new UnityEngine.UI.Image[selectSkin.Length];
            for (int i = 0; i < selectSkin.Length; i++)
            {
                var row = selectSkin[i].transform.parent;
                if (row.TryGetComponent<UnityEngine.UI.LayoutElement>(out var element))
                    element.minHeight = element.preferredHeight = SkinRowHeight;
                skinRows[i] = row.GetComponent<UnityEngine.UI.Image>();
                StyleSurface(row, UIFactory.PanelColor);
                FitPreview(row);
                SetRect(skinTitles[i].transform, .315f, .785f, .96f, .965f);
                StyleLabel(skinTitles[i], 43, UIFactory.White, TextAlignmentOptions.Left, true);
                SetRect(skinDescriptions[i].transform, .315f, .505f, .96f, .785f);
                StyleLabel(skinDescriptions[i], 38, UIFactory.Muted, TextAlignmentOptions.TopLeft);
                SetRect(skinState[i].transform, .04f, .353f, .96f, .505f);
                StyleLabel(skinState[i], 36, UIFactory.Muted, TextAlignmentOptions.Left);
                SetRect(selectSkin[i].transform, .04f, .032f, .96f, .345f);
                StyleButton(selectSkin[i], ButtonSurface, UIFactory.White, 37);

                var accent = row.Find("SelectedAccent");
                if (accent == null)
                    accent = UIFactory.Panel("SelectedAccent", row, .012f, .08f, .019f, .92f, UIFactory.Cyan);
                selectedAccents[i] = accent.GetComponent<UnityEngine.UI.Image>();
                selectedAccents[i].raycastTarget = false;
                accent.gameObject.SetActive(false);
            }

            SetRect(status.transform, .08f, .137f, .92f, .218f);
            StyleLabel(status, 38, UIFactory.Muted, TextAlignmentOptions.Center);
            SetRect(restore.transform, .07f, .052f, .65f, .128f);
            StyleButton(restore, ButtonSurface, UIFactory.White, 31);
            SetRect(back.transform, .68f, .052f, .93f, .128f);
            StyleButton(back, ButtonSurface, UIFactory.White, 33);

            var choice = editorChoice.transform;
            StyleSurface(choice.Find("Card"), UIFactory.PanelColor);
            SetRect(choice.Find("Card"), .07f, .19f, .93f, .81f);
            StyleChildLabel(choice, "Title", .12f, .696f, .88f, .77f, 56, UIFactory.White, true, TextAlignmentOptions.Center);
            StyleChildLabel(choice, "Explanation", .12f, .61f, .88f, .68f, 31, UIFactory.Muted, false, TextAlignmentOptions.Center);
            SetRect(editorSuccess.transform, .13f, .505f, .87f, .585f);
            SetRect(editorCancel.transform, .13f, .405f, .87f, .485f);
            SetRect(editorDeferred.transform, .13f, .305f, .87f, .385f);
            SetRect(editorError.transform, .13f, .205f, .87f, .285f);
            StyleButton(editorSuccess, UIFactory.Cyan, UIFactory.Background, 33);
            StyleButton(editorCancel, ButtonSurface, UIFactory.White, 33);
            StyleButton(editorDeferred, ButtonSurface, UIFactory.White, 30);
            StyleButton(editorError, ButtonSurface, UIFactory.White, 33);
        }

        static void FitPreview(Transform row)
        {
            // Previously saved rows have the frame directly under the row.
            var frame = row.Find("Preview");
            if (!frame) return;
            var slot = UIFactory.Rect("PreviewSlot", row, .04f, .525f, .29f, .945f);
            slot.SetSiblingIndex(frame.GetSiblingIndex());
            frame.SetParent(slot, false);
            var fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;
            var field = frame.Find("Field");
            if (field && field.TryGetComponent<Image>(out var image)) image.preserveAspect = true;
        }

        static void SetRect(Transform target, float left, float bottom, float right, float top)
        {
            if (!(target is RectTransform rect)) return;
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void StyleLabel(TMP_Text label, float size, Color color, TextAlignmentOptions alignment, bool bold = false)
        {
            if (label == null) return;
            label.fontSize = label.fontSizeMax = size;
            label.fontSizeMin = size * .82f;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.raycastTarget = false;
        }

        static void StyleChildLabel(Transform root, string name, float left, float bottom, float right, float top,
            float size, Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var child = root != null ? root.Find(name) : null;
            SetRect(child, left, bottom, right, top);
            if (child != null) StyleLabel(child.GetComponent<TMP_Text>(), size, color, alignment, bold);
        }

        static void StyleSurface(Transform target, Color color)
        {
            if (target == null || !target.TryGetComponent<UnityEngine.UI.Image>(out var image)) return;
            image.color = color;
            UIShadedSurface.Apply(image, .08f);
            var shadow = target.GetComponent<UnityEngine.UI.Shadow>();
            if (shadow != null) shadow.effectColor = new Color(.005f, .012f, .02f, .38f);
        }

        static void StyleButton(UnityEngine.UI.Button button, Color color, Color caption, float size)
        {
            if (button == null) return;
            if (button.targetGraphic != null) button.targetGraphic.color = color;
            StyleLabel(button.GetComponentInChildren<TMP_Text>(), size, caption, TextAlignmentOptions.Center, true);
        }

        void StyleSkinState(int index, bool selected)
        {
            if (skinRows == null || index >= skinRows.Length) return;
            skinRows[index].color = selected ? UIFactory.SelectedPanelColor : UIFactory.PanelColor;
            selectedAccents[index].gameObject.SetActive(selected);
            skinTitles[index].color = selected ? UIFactory.Cyan : UIFactory.White;
            skinState[index].color = selected ? UIFactory.Cyan : UIFactory.Muted;
            var button = selectSkin[index];
            StyleButton(button, selected ? UIFactory.Cyan : ButtonSurface,
                selected ? UIFactory.Background : button.interactable ? UIFactory.White : UIFactory.Muted, 37);
            var colors = button.colors;
            // Keep the chosen style clear even while its selection button is disabled.
            colors.disabledColor = selected ? Color.white : new Color(.62f, .70f, .76f, 1);
            button.colors = colors;
        }

        public void Refresh(GameManager manager)
        {
            var purchases = manager.Purchases; var cosmetics = manager.Cosmetics;
            bool monetization = manager.MonetizationEnabled;
            bool busy = monetization && purchases.IsBusy;
            stars.text = L10n.Tr("Звёзды: ", "Stars: ") + manager.Progression.TotalStars + " / " + (ProgressionService.LevelCount * 3) + L10n.Tr(" • остаются у тебя", " • yours to keep");
            transform.Find("Heading").GetComponent<TMP_Text>().text = monetization
                ? L10n.Tr("Магазин и облики", "Shop and styles")
                : L10n.Tr("Облики змейки и поля", "Snake and board styles");
            transform.Find("RemoveAdsCard").gameObject.SetActive(monetization);
            transform.Find("SkinsHeading").gameObject.SetActive(monetization);
            SetRect(transform.Find("Skins"), .07f, monetization ? .228f : .142f, .93f, monetization ? .500f : .747f);
            SetRect(back.transform, monetization ? .68f : .07f, .052f, .93f, .128f);
            restore.gameObject.SetActive(monetization);
            status.gameObject.SetActive(monetization);
            if (monetization)
            {
                bool owned = purchases.IsOwned(PurchaseCatalog.RemoveAdsProductId);
                adStatus.text = owned ? L10n.Tr("Обязательная реклама отключена. Бонусные видео доступны по желанию.", "Forced ads removed. Reward videos are optional.") : L10n.Tr("Обязательные показы отключаются навсегда. Бонусные видео — по желанию.", "Remove forced ads forever. Reward videos stay optional.");
                removeAds.GetComponentInChildren<TMP_Text>().text = owned ? L10n.Tr("Уже куплено", "Purchased") : purchases.GetPriceLabel(PurchaseCatalog.RemoveAdsProductId);
                removeAds.interactable = purchases.CanBuy(PurchaseCatalog.RemoveAdsProductId);
                restore.interactable = !busy && purchases.IsReady;
                status.text = L10n.LocalizeExisting(purchases.StatusMessage);
            }
            for (int i = 0; i < selectSkin.Length; i++)
            {
                var definition = CosmeticCatalog.All[i];
                bool unlocked = cosmetics.IsUnlocked(definition.Id);
                bool visible = monetization || !definition.IsPremium || unlocked;
                selectSkin[i].transform.parent.gameObject.SetActive(visible);
                if (!visible) continue;
                skinTitles[i].text = definition.Title;
                skinDescriptions[i].text = definition.Description;
                bool selected = cosmetics.Current.Id == definition.Id;
                skinState[i].text = definition.IsPremium ? (unlocked ? L10n.Tr("Набор приобретён", "Style purchased") : L10n.Tr("Постоянный набор • без преимуществ", "Permanent style • cosmetic only"))
                    : definition.RequiredStars == 0 ? L10n.Tr("Доступна всем", "Free for everyone") : (unlocked ? L10n.Tr("Открыта за ", "Unlocked at ") : L10n.Tr("Откроется за ", "Unlocks at ")) + definition.RequiredStars + L10n.Tr(" звёзд • без расходования", " stars • keep your stars");
                selectSkin[i].GetComponentInChildren<TMP_Text>().text = selected ? L10n.Tr("Выбран", "Selected") : unlocked ? L10n.Tr("Выбрать", "Select")
                    : definition.IsPremium ? purchases.GetPriceLabel(definition.ProductId) : manager.Progression.TotalStars + " / " + definition.RequiredStars + L10n.Tr(" звёзд", " stars");
                selectSkin[i].interactable = !busy && !selected && (unlocked || monetization && definition.IsPremium && purchases.CanBuy(definition.ProductId));
                StyleSkinState(i, selected);
            }
            back.interactable = true;
            editorChoice.SetActive(monetization && Application.isEditor && purchases.IsEditorChoice && purchases.State != PurchaseState.Deferred);
            if (editorChoice.activeSelf) editorChoice.transform.SetAsLastSibling();
        }
    }
}
