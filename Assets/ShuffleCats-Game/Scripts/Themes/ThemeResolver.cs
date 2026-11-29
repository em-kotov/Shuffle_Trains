using ShuffleCats.Shopping;

namespace ShuffleCats.Themes
{
    public static class ThemeResolver
    {
        public static Theme GetEquipped(ShopCatalog catalog, IShopRepository repository)
        {
            if (catalog == null)
            {
                return null;
            }

            string equippedId = repository.GetEquipped();

            if (string.IsNullOrEmpty(equippedId) == false)
            {
                Theme theme = catalog.Find(equippedId);

                if (theme != null)
                {
                    return theme;
                }
            }

            return catalog.GetDefaultEquipped();
        }
    }
}
