using System.Collections.Generic;
using ShuffleCats.Shopping;
using ShuffleCats.Themes;
using ShuffleCats.UI.ShopContent;
using ShuffleCats.Yandex;
using UnityEngine;
using UnityEngine.UI;

namespace ShuffleCats.UI.UIHandlers
{
    public class ShopUI : UIPanel
    {
        private readonly List<ShopSectionUI> Sections = new List<ShopSectionUI>();
        private readonly List<ShopSlotUI> Slots = new List<ShopSlotUI>();

        [SerializeField] private Shop _shop;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Transform _sectionsParent;
        [SerializeField] private ShopSectionUI _sectionPrefab;
        [SerializeField] private ShopSlotUI _slotPrefab;

        private void OnEnable()
        {
            _openButton.onClick.AddListener(OnOpenClicked);
            _closeButton.onClick.AddListener(OnCloseClicked);
            _openButton.onClick.AddListener(OnButtonClicked);
            _closeButton.onClick.AddListener(OnButtonClicked);
            _shop.Changed += OnShopChanged;
            OnCloseClicked();
        }

        private void OnDisable()
        {
            _openButton.onClick.RemoveListener(OnOpenClicked);
            _closeButton.onClick.RemoveListener(OnCloseClicked);
            _openButton.onClick.RemoveListener(OnButtonClicked);
            _closeButton.onClick.RemoveListener(OnButtonClicked);
            _shop.Changed -= OnShopChanged;
            YandexSdk.SetShopOpen(false);
        }

        private void OnOpenClicked()
        {
            _openButton.interactable = false;
            Rebuild();
            Show();
            YandexSdk.SetShopOpen(true);
        }

        private void OnCloseClicked()
        {
            Hide();
            _openButton.interactable = true;
            YandexSdk.SetShopOpen(false);
        }

        private void Rebuild()
        {
            ClearSections();

            if (_shop.Catalog == null)
            {
                return;
            }

            ShopSectionUI sectionUI = Instantiate(_sectionPrefab, _sectionsParent);
            sectionUI.SetHeader(_shop.Catalog.ShopHeader);

            ShopInventory inventory = _shop.ReadInventory();
            foreach (Theme theme in _shop.Catalog.Themes)
            {
                if (theme == null)
                {
                    continue;
                }

                ShopSlotUI slot = Instantiate(_slotPrefab, sectionUI.SlotsParent);
                slot.Bind(theme, _shop, GameAudio, inventory);
                Slots.Add(slot);
            }

            Sections.Add(sectionUI);
            var scroll = _sectionsParent.GetComponentInParent<ScrollRect>();

            if (scroll != null)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1;
            }
        }

        private void OnShopChanged()
        {
            if (Slots.Count == 0)
                return;

            ShopInventory inventory = _shop.ReadInventory();
            foreach (ShopSlotUI slot in Slots)
            {
                if (slot != null)
                {
                    slot.Refresh(inventory);
                }
            }
        }

        private void ClearSections()
        {
            foreach (ShopSectionUI section in Sections)
            {
                if (section != null)
                {
                    section.gameObject.SetActive(false);
                    Destroy(section.gameObject);
                }
            }

            Sections.Clear();
            Slots.Clear();
        }
    }
}
