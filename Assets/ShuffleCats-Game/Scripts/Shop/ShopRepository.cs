using System.Collections.Generic;
using ShuffleCats.GameManagers;
using ShuffleCats.Themes;
using UnityEngine;

namespace ShuffleCats.Shopping
{
    public class ShopRepository : IShopRepository
    {
        public ShopRepository(ShopCatalog catalog)
        {
            if (catalog != null && PlayerPrefs.GetInt(SaveKeys.ShopSeeded, 0) == 0)
            {
                Seed(catalog);
            }
        }

        public ShopInventory ReadInventory()
        {
            return new ShopInventory(LoadOwned(), GetEquipped());
        }

        public void MarkOwned(string id)
        {
            var owned = LoadOwned();
            if (owned.Add(id))
            {
                PlayerPrefs.SetString(SaveKeys.ShopOwned, string.Join(",", owned));
                LocalSave.Save();
            }
        }

        public string GetEquipped()
        {
            return PlayerPrefs.GetString(SaveKeys.ShopEquipped, string.Empty);
        }

        public void SetEquipped(string id)
        {
            PlayerPrefs.SetString(SaveKeys.ShopEquipped, id);
            LocalSave.Save();
        }

        private void Seed(ShopCatalog catalog)
        {
            List<string> ownedIds = new List<string>();

            foreach (Theme theme in catalog.Themes)
            {
                if (theme != null && theme.OwnedByDefault)
                {
                    ownedIds.Add(theme.Id);
                }
            }

            PlayerPrefs.SetString(SaveKeys.ShopOwned, string.Join(",", ownedIds));

            Theme defaultEquipped = catalog.GetDefaultEquipped();

            if (defaultEquipped != null)
            {
                PlayerPrefs.SetString(SaveKeys.ShopEquipped, defaultEquipped.Id);
            }

            PlayerPrefs.SetInt(SaveKeys.ShopSeeded, 1);
            LocalSave.Save();
        }

        private HashSet<string> LoadOwned()
        {
            HashSet<string> result = new HashSet<string>();
            string raw = PlayerPrefs.GetString(SaveKeys.ShopOwned, string.Empty);

            if (string.IsNullOrEmpty(raw))
            {
                return result;
            }

            foreach (string id in raw.Split(','))
            {
                if (string.IsNullOrEmpty(id) == false)
                {
                    result.Add(id);
                }
            }

            return result;
        }
    }
}
