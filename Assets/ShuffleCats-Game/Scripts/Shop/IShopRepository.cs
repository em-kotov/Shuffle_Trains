namespace ShuffleCats.Shopping
{
    public interface IShopRepository
    {
        ShopInventory ReadInventory();

        void MarkOwned(string id);

        string GetEquipped();

        void SetEquipped(string id);
    }
}
