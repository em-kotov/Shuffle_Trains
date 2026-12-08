using ShuffleCats.Audio;
using ShuffleCats.Languages;
using ShuffleCats.Shopping;
using ShuffleCats.Themes;
using ShuffleCats.UI.UIHandlers;
using TMPro;
using UnityEngine;

namespace ShuffleCats.UI.ShopContent
{
    public class ShopSlotUI : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(92, 62, 47, 255);
        private static readonly Color Cream = new Color32(255, 247, 229, 255);
        private static readonly Color Border = new Color32(190, 162, 122, 255);
        private static readonly Color Selected = new Color32(214, 232, 176, 255);
        private static readonly Color SelectedBorder = new Color32(108, 150, 81, 255);
        [SerializeField] private UnityEngine.UI.Image _icon;
        [SerializeField] private TextMeshProUGUI _price;
        [SerializeField] private TextMeshProUGUI _status;
        [SerializeField] private UnityEngine.UI.Button _actionButton;

        private IGameAudio _audio;
        private Theme _theme;
        private Shop _shop;
        private LanguageCardGraphic _card;
        private LanguageCardGraphic _buttonFace;
        private TMP_Text _name;
        private UnityEngine.UI.Image _board;
        private UnityEngine.UI.Image _stationA;
        private UnityEngine.UI.Image _stationB;
        private GameObject _check;
        private RectTransform _priceRow;

        public void Bind(Theme theme, Shop shop, IGameAudio audio, ShopInventory inventory)
        {
            _theme = theme;
            _shop = shop;

            if (_card == null)
                BuildCard();

            LocalizationBinder.Set(_name, theme.DisplayName);

            if (theme.BackgroundSprite != null)
            {
                _icon.sprite = theme.BackgroundSprite;
            }
            else
            {
                _icon.sprite = theme.SlotIcon;
            }

            _board.sprite = theme.PlayAreaSprite;

            _board.enabled = _board.sprite != null;

            _stationA.sprite = theme.StationSpriteA;
            _stationB.sprite = theme.StationSpriteB;

            _stationA.enabled = _stationA.sprite != null;

            _stationB.enabled = _stationB.sprite != null;

            _audio = audio;

            Refresh(inventory);
        }

        public void Refresh(ShopInventory inventory)
        {
            const int priceRowHeight = 22;
            const int lockedStatusHeight = 20;
            const int unlockedStatusHeight = 44;
            const int equippedStatusLeftPadding = 25;
            const int statusSidePadding = 4;

            if (_theme == null || _shop == null)
            {
                return;
            }

            SlotStatus status = inventory.GetStatus(_theme.Id);
            bool equipped = status == SlotStatus.Equipped;

            bool locked = status == SlotStatus.Locked;

            ApplySelection(_card, equipped);
            ApplySelection(_buttonFace, equipped);
            _check.SetActive(equipped);
            _priceRow.gameObject.SetActive(locked);
            _status.color = Ink;
            float statusBottom;

            if (locked)
            {
                statusBottom = priceRowHeight;
            }
            else
            {
                statusBottom = 0;
            }

            float statusHeight;

            if (locked)
            {
                statusHeight = lockedStatusHeight;
            }
            else
            {
                statusHeight = unlockedStatusHeight;
            }

            float statusLeft;

            if (equipped)
            {
                statusLeft = equippedStatusLeftPadding;
            }
            else
            {
                statusLeft = statusSidePadding;
            }

            SetBand(_status.rectTransform, statusBottom, statusHeight, statusLeft, statusSidePadding);

            switch (status)
            {
                case SlotStatus.Locked:
                    LocalizationBinder.Set(_status, "Buy");
                    _price.text = _theme.Price.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                    _actionButton.interactable = true;
                    break;

                case SlotStatus.Owned:
                    LocalizationBinder.Set(_status, "Equip");
                    _price.text = string.Empty;
                    _actionButton.interactable = true;
                    break;

                case SlotStatus.Equipped:
                    LocalizationBinder.Set(_status, "Equipped");
                    _price.text = string.Empty;
                    _actionButton.interactable = false;
                    break;
            }
        }

        private static void ApplySelection(LanguageCardGraphic card, bool equipped)
        {
            card.color = equipped ? Selected : Cream;
            card.BorderColor = equipped ? SelectedBorder : Border;
            card.SetVerticesDirty();
        }

        private static void StyleText(TMP_Text text, float size)
        {
            const int minimumFontSize = 12;

            var font = Resources.Load<TMP_FontAsset>("Fonts/Eno Black SDF");

            if (font != null)
            {
                text.font = font;
                text.fontSharedMaterial = font.material;
            }

            text.fontStyle = FontStyles.Normal;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = minimumFontSize;
            text.enableAutoSizing = true;
            text.enableWordWrapping = false;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Ink;
            text.margin = Vector4.zero;
            text.raycastTarget = false;
        }

        private static LanguageCardGraphic CreateCard(RectTransform rect, bool interactive)
        {
            var card = rect.gameObject.AddComponent<LanguageCardGraphic>();
            card.color = Cream;
            card.BorderColor = Border;
            card.raycastTarget = interactive;
            return card;
        }

        private static UnityEngine.UI.Image CreatePreviewImage(
            string name,
            Transform parent,
            Vector2 position,
            Vector2 size)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            RectTransform rect = UIRectFactory.Create(name, parent);
            rect.gameObject.layer = parent.gameObject.layer;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            return rect;
        }

        private static void Fill(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }

        private static void SetBand(RectTransform rect, float bottom, float height, float left, float right)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.pivot = new Vector2(0.5f, 0);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
        }

        private void BuildCard()
        {
            const int cardCornerRadius = 10;
            const int nameFontSize = 19;
            const int previewCropPadding = 2;
            const int previewCornerRadius = 6;
            const int actionButtonPadding = 10;
            const int actionButtonHeight = 44;
            const int statusFontSize = 17;
            const int priceRowBottom = 2;
            const int priceRowHeight = 22;
            const int priceRowSidePadding = 4;
            const int priceItemSpacing = 4;
            const int priceFontSize = 15;
            const int coinIconSize = 14;
            const int checkmarkSize = 18;

            var oldBackground = GetComponent<UnityEngine.UI.Image>();

            if (oldBackground != null)
                oldBackground.enabled = false;

            RectTransform face = CreateRect("CardFace", transform);
            Fill(face);
            face.SetAsFirstSibling();
            _card = CreateCard(face, true);
            _card.Radius = cardCornerRadius;
            LanguageCardGraphic.AddShadow(face);

            _name = CreateRect("ThemeName", transform).gameObject.AddComponent<TextMeshProUGUI>();
            StyleText(_name, nameFontSize);
            _name.rectTransform.anchorMin = new Vector2(0, 1);
            _name.rectTransform.anchorMax = Vector2.one;
            _name.rectTransform.pivot = new Vector2(0.5f, 1);
            _name.rectTransform.anchoredPosition = new Vector2(0, -8);
            _name.rectTransform.sizeDelta = new Vector2(-16, 28);

            RectTransform preview = CreateRect("Preview", transform);
            preview.anchorMin = new Vector2(0, 1);
            preview.anchorMax = Vector2.one;
            preview.pivot = new Vector2(0.5f, 1);
            preview.anchoredPosition = new Vector2(0, -42);
            preview.sizeDelta = new Vector2(-20, 98);
            CreateCard(preview, false);
            RectTransform crop = CreateRect("Crop", preview);
            Fill(crop, previewCropPadding);
            var maskFace = CreateCard(crop, false);
            maskFace.BorderWidth = 0;
            maskFace.Radius = previewCornerRadius;
            crop.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = true;
            _icon.rectTransform.SetParent(crop, false);
            Fill(_icon.rectTransform);
            _icon.type = UnityEngine.UI.Image.Type.Simple;
            _icon.color = Color.white;
            _icon.preserveAspect = false;
            _icon.raycastTarget = false;
            _board = CreatePreviewImage("Board", crop, Vector2.zero, new Vector2(80, 80));
            _stationA = CreatePreviewImage("StationA", crop, new Vector2(-42, -24), new Vector2(28, 28));
            _stationB = CreatePreviewImage("StationB", crop, new Vector2(42, 24), new Vector2(28, 28));

            var buttonRect = (RectTransform)_actionButton.transform;
            SetBand(buttonRect, actionButtonPadding, actionButtonHeight, actionButtonPadding, actionButtonPadding);
            var oldFace = _actionButton.GetComponent<UnityEngine.UI.Image>();

            if (oldFace != null)
                oldFace.enabled = false;

            foreach (TMP_Text unused in _actionButton.GetComponentsInChildren<TMP_Text>(true))
                unused.gameObject.SetActive(false);

            RectTransform buttonFace = CreateRect("Face", buttonRect);
            Fill(buttonFace);
            buttonFace.SetAsFirstSibling();
            _buttonFace = CreateCard(buttonFace, true);
            LanguageCardGraphic.AddShadow(buttonFace);
            _actionButton.targetGraphic = _buttonFace;
            var colors = _actionButton.colors;
            colors.normalColor = colors.selectedColor = colors.disabledColor = Color.white;
            colors.highlightedColor = new Color(1, 0.96f, 0.84f);
            colors.pressedColor = new Color(0.84f, 0.9f, 0.73f);
            _actionButton.colors = colors;
            _status.rectTransform.SetParent(buttonRect, false);
            StyleText(_status, statusFontSize);
            _priceRow = CreateRect("PriceRow", buttonRect);
            SetBand(_priceRow, priceRowBottom, priceRowHeight, priceRowSidePadding, priceRowSidePadding);
            var priceLayout = _priceRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            priceLayout.childAlignment = TextAnchor.MiddleCenter;
            priceLayout.spacing = priceItemSpacing;
            priceLayout.childControlWidth = true;
            priceLayout.childControlHeight = false;
            priceLayout.childForceExpandWidth = priceLayout.childForceExpandHeight = false;
            _price.rectTransform.SetParent(_priceRow, false);
            StyleText(_price, priceFontSize);
            _price.rectTransform.sizeDelta = new Vector2(0, priceRowHeight);
            var coin = _price.transform.Find("CoinIcon") as RectTransform;

            if (coin != null)
            {
                coin.SetParent(_priceRow, false);
                coin.SetAsFirstSibling();
                coin.pivot = Vector2.one * 0.5f;
                coin.localRotation = Quaternion.identity;
                coin.localScale = Vector3.one;
                coin.sizeDelta = Vector2.one * coinIconSize;
                var coinLayout = coin.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                coinLayout.minWidth = coinLayout.preferredWidth = coinIconSize;
                coinLayout.flexibleWidth = 0;
                var coinImage = coin.GetComponent<UnityEngine.UI.Image>();
                coinImage.preserveAspect = true;
                coinImage.raycastTarget = false;
            }

            var coinShadow = _price.transform.Find("CoinIconShadow");

            if (coinShadow != null)
                coinShadow.gameObject.SetActive(false);

            var check = CreatePreviewImage("Selected", buttonRect, Vector2.zero, Vector2.one * checkmarkSize);
            check.rectTransform.anchorMin = check.rectTransform.anchorMax = new Vector2(0, 0.5f);
            check.rectTransform.anchoredPosition = new Vector2(16, 0);
            var canvas = GetComponentInParent<Canvas>();
            ResponsiveGameUI responsive;

            if (canvas != null)
            {
                responsive = canvas.GetComponent<ResponsiveGameUI>();
            }
            else
            {
                responsive = null;
            }

            Transform root;

            if (responsive != null)
            {
                root = responsive.SafeRoot;
            }
            else if (canvas != null)
            {
                root = canvas.transform;
            }
            else
            {
                root = null;
            }

            Transform source;

            if (root != null)
            {
                source = root.Find("OptionsPanel/MusicToggle/Background/Checkmark");
            }
            else
            {
                source = null;
            }

            if (source != null)
            {
                check.sprite = source.GetComponent<UnityEngine.UI.Image>()?.sprite;
            }
            else
            {
                check.sprite = null;
            }

            check.color = new Color32(76, 125, 62, 255);
            _check = check.gameObject;
            buttonRect.SetAsLastSibling();
        }

        private void OnEnable() => _actionButton.onClick.AddListener(OnClick);

        private void OnDisable() => _actionButton.onClick.RemoveListener(OnClick);

        private void OnClick()
        {
            if (_theme == null || _shop == null)
            {
                return;
            }

            SlotStatus status = _shop.ReadInventory().GetStatus(_theme.Id);

            switch (status)
            {
                case SlotStatus.Locked:
                    _shop.TryBuy(_theme);
                    break;

                case SlotStatus.Owned:
                    _shop.Equip(_theme);
                    break;
            }

            _audio?.PlayUIClick();
        }
    }
}
