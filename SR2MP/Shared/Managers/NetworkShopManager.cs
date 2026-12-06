using Il2CppInterop.Runtime;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Economy;
using Il2CppMonomiPark.SlimeRancher.Shop;

namespace SR2MP.Shared.Managers;

/// <summary>
/// The shop manager, used for the pronto market and caretaker shop
/// </summary>
internal static class NetworkShopManager
{
    private static ShopDirector? director;

    private static ShopDirector? Director
    {
        get
        {
            if (director != null) return director;

            director = Object.FindObjectOfType(Il2CppType.Of<ShopDirector>())?.TryCast<ShopDirector>();

            return director;
        }
    }

    internal static ShopDataModel? Model => Director?._dataModel;

    /// <summary>
    /// The purchase set for a category
    /// </summary>
    internal static ShopDataPurchaseSet? GetOrCreate(string category, int seed)
    {
        var sets = Model?._shopPurchasesByCategory;

        if (sets == null) return null;

        if (sets.TryGetValue(category, out var existing) && existing != null) return existing;

        var set = new ShopDataPurchaseSet
        {
            _categoryIdentifier = category,
            _seed               = seed
        };

        sets[category] = set;

        return set;
    }

    /// <summary>
    /// Counts <paramref name="count"/> more of an item as bought in a category's set
    /// </summary>
    internal static void AddPurchase(ShopDataPurchaseSet set, string itemId, AcquireGadgetType unlock, int count)
    {
        var id   = new ShopItemId(itemId);
        var info = new ShopDataItemInfo(ref id, unlock);

        set.AddPurchase(ref info, count);
    }
}