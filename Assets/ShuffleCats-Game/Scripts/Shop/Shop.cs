using System;
using UnityEngine;
using ShuffleCats.Themes;
using ShuffleCats.GameManagers;

namespace ShuffleCats.Shopping
{
    public class Shop : MonoBehaviour
    {
        [SerializeField] private ShopCatalog _catalog;

        private IShopRepository _repository;
        private IWalletSpender _wallet;

        public event Action Changed;

        public ShopCatalog Catalog => _catalog;

        private void OnEnable() => LocalSave.Restored += OnSaveRestored;

        private void OnDisable() => LocalSave.Restored -= OnSaveRestored;

        private void OnSaveRestored() => Changed?.Invoke();

        public void Initialize(IWalletSpender wallet, IShopRepository repository)
        {
            _wallet = wallet;
            _repository = repository;
        }

        public ShopInventory ReadInventory() => _repository?.ReadInventory() ?? default;

        public bool TryBuy(Theme theme)
        {
            if (theme == null || _wallet == null || _repository == null)
            {
                return false;
            }

            if (ReadInventory().IsOwned(theme.Id))
            {
                return false;
            }

            if (_wallet.TrySpend(theme.Price) == false)
            {
                return false;
            }

            _repository.MarkOwned(theme.Id);
            Changed?.Invoke();
            return true;
        }

        public void Equip(Theme theme)
        {
            if (theme == null || _repository == null || ReadInventory().IsOwned(theme.Id) == false)
            {
                return;
            }

            _repository.SetEquipped(theme.Id);
            Changed?.Invoke();
        }
    }
}
