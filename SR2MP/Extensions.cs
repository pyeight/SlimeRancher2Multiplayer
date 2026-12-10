using System.Text;
using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Economy;
using SR2MP.Components.Actor;

namespace SR2MP;

internal static class Extensions
{
    internal static string RandomHexColor()
    {
        var channels = new int[3];

        for (var i = 0; i < channels.Length; i++)
            channels[i] = UnityEngine.Random.Range(0, 256);

        return $"{channels[0]:X2}{channels[1]:X2}{channels[2]:X2}";
    }

    /// <summary>
    /// Six or eight hex digits, as in RRGGBB or RRGGBBAA
    /// </summary>
    internal static bool IsValidHexColor(string? value)
    {
        if (value is not { Length: 6 or 8 }) return false;

        return value.All(Uri.IsHexDigit);
    }

    /// <summary>
    /// The network component of the object an actor is currently shown as, if it has one
    /// </summary>
    internal static bool TryGetNetworkComponent(this IdentifiableModel model, out NetworkActor component)
    {
        var shownAs = model.GetGameObject();

        if (!shownAs)
        {
            component = null!;
            return false;
        }

        return shownAs.TryGetComponent(out component);
    }

    public static T GetOrAddComponent<T>(this GameObject target) where T : Component
        => target.TryGetComponent<T>(out var existing) ? existing : target.AddComponent<T>();

    public static string ToStringYesOrNo(this bool value) => value ? "Yes" : "No";

    private static CurrencyDefinition? sprinkleCurrency;

    internal static bool TryAddSprinkles(int amount, bool showUINotification = true)
    {
        sprinkleCurrency ??= FindSprinkles();

        if (sprinkleCurrency == null)
        {
            SrLogger.LogDebug("No sprinkle currency found");
            return false;
        }

        SceneContext.Instance.PlayerState.AddCurrency(sprinkleCurrency.Cast<ICurrency>(), amount, showUINotification, null!);
        return true;
    }

    private static CurrencyDefinition? FindSprinkles()
    {
        foreach (var currency in Resources.FindObjectsOfTypeAll<CurrencyDefinition>())
        {
            if (currency.name.Contains("sprinkle", StringComparison.OrdinalIgnoreCase)) return currency;

            if (currency._identifier?.Contains("sprinkle", StringComparison.OrdinalIgnoreCase) == true) return currency;
        }

        return null;
    }

    /// <summary>
    /// The names of an object and its parents, from the root down
    /// </summary>
    public static string HierarchyPath(this GameObject target)
    {
        var path = new StringBuilder();

        for (var node = target.transform; node != null; node = node.parent)
            path.Insert(0, "/" + node.name);

        return path.ToString();
    }
}