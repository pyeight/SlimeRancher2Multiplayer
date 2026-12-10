using HarmonyLib;
using Il2CppMonomiPark.SlimeRancher.Economy;
using Il2CppMonomiPark.SlimeRancher.UI.Framework.Data;
using SR2MP.Packets.Economy;
using SR2MP.Shared.Managers;

namespace SR2MP.Patches.Economy;

internal static class CurrencyPatch
{
    // Needed for Set/AddCurrency patches,
    // the postfixes already send a packet with UI notification/source info
    private static bool handlingCurrencyCall;

    [HarmonyPatch(typeof(PlayerState), nameof(PlayerState.AddCurrency))]
    internal static class AddCurrency
    {
        public static void Prefix() => handlingCurrencyCall = true;

        public static void Postfix(ICurrency currencyDefinition, bool showUiNotification, IUIDisplayData sourceOfChange,
            PlayerState __instance)
        {
            if (HandlingPacket) return;

            // The game can pass null here even though the signature says it can't
            // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
            if (currencyDefinition is null) return;

            SendBalance(__instance, currencyDefinition, showUiNotification, sourceOfChange);
        }

        public static Exception? Finalizer(Exception? __exception) => EndCurrencyCall(__exception);
    }

    // Lucky Slime coins
    [HarmonyPatch(typeof(PlayerState), nameof(PlayerState.AddCurrencyDisplayDelta))]
    internal static class AddCurrencyDisplayDelta
    {
        public static void Prefix() => handlingCurrencyCall = true;

        public static void Postfix(ICurrency currencyDefinition, bool showUiNotification, IUIDisplayData sourceOfChange,
            PlayerState __instance)
        {
            if (HandlingPacket) return;

            // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
            if (currencyDefinition is null) return;

            SendBalance(__instance, currencyDefinition, showUiNotification, sourceOfChange);
        }

        public static Exception? Finalizer(Exception? __exception) => EndCurrencyCall(__exception);
    }

    [HarmonyPatch(typeof(PlayerState), nameof(PlayerState.SpendCurrency))]
    internal static class SpendCurrency
    {
        public static void Prefix() => handlingCurrencyCall = true;

        public static void Postfix(ICurrency currency, IUIDisplayData sourceOfChange, PlayerState __instance)
        {
            if (HandlingPacket) return;

            SendBalance(__instance, currency, true, sourceOfChange);
        }

        public static Exception? Finalizer(Exception? __exception) => EndCurrencyCall(__exception);
    }

    [HarmonyPatch(typeof(PlayerState), nameof(PlayerState.HandleModelCurrencyChanged))]
    internal static class HandleModelCurrencyChanged
    {
        public static void Postfix(ICurrency currency, int oldAmount, int newAmount)
        {
            if (HandlingPacket || handlingCurrencyCall) return;

            if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;

            if (oldAmount == newAmount)
                return;

            if (SystemContext.Instance.SceneLoader.IsSceneLoadInProgress)
                return;

            Main.SendToAllOrServer(new CurrencyPacket
            {
                NewAmount = newAmount,
                CurrencyType = (byte)currency.PersistenceId,
                ShowUINotification = true,
                SourceIdent = -1
            });
        }
    }

    private static void SendBalance(PlayerState state, ICurrency currency, bool showNotification, IUIDisplayData source)
    {
        Main.SendToAllOrServer(new CurrencyPacket
        {
            CurrencyType = (byte)currency.PersistenceId,
            NewAmount = state._model.GetCurrencyAmount(currency),
            ShowUINotification = showNotification,
            SourceIdent = GetSourceIdent(source)
        });
    }

    private static int GetSourceIdent(IUIDisplayData? sourceOfChange)
    {
        var identType = sourceOfChange?.TryCast<IdentifiableType>();
        return identType != null ? NetworkActorManager.GetPersistentID(identType) : -1;
    }

    private static Exception? EndCurrencyCall(Exception? exception)
    {
        handlingCurrencyCall = false;
        return exception;
    }
}