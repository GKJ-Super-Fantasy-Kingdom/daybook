using System;
using BepInEx.Configuration;

namespace Daybook
{
    internal enum HudMode { Both, LedgerOnly, StripOnly, Hidden }

    [Flags]
    internal enum ResourceGroups
    {
        None = 0,
        Materials = 1,
        FoodAndSupplies = 2,
        Currency = 4,
        Progression = 8
    }

    internal readonly struct LedgerFilter
    {
        internal readonly ResourceGroups Groups;
        internal readonly bool ActivityOnly;

        internal LedgerFilter(ResourceGroups groups, bool activityOnly)
        {
            Groups = groups;
            ActivityOnly = activityOnly;
        }

        internal bool Includes(string group, Balance balance, bool recording)
        {
            var category = group switch
            {
                "Materials" => ResourceGroups.Materials,
                "Food and supplies" => ResourceGroups.FoodAndSupplies,
                "Currency" => ResourceGroups.Currency,
                "Progression" => ResourceGroups.Progression,
                _ => ResourceGroups.None
            };
            return (Groups & category) == category && (!ActivityOnly || (recording && HasActivity(balance)));
        }

        private static bool HasActivity(Balance balance) => balance.Earned > 0 || balance.Spent > 0 ||
            (balance.Dawn.HasValue && balance.Now.HasValue && balance.Dawn != balance.Now);
    }

    internal sealed class DisplaySettings
    {
        private readonly ConfigEntry<bool> showOverlay, activityOnly, highContrast;
        private readonly ConfigEntry<bool> materials, foodAndSupplies, currency, progression;
        private readonly ConfigEntry<HudMode> mode;

        internal DisplaySettings(ConfigFile config)
        {
            showOverlay = config.Bind("Display", "ShowOverlay", true,
                "Allow the Daybook HUD. False hides both views and overrides HudMode. Recording continues.");
            mode = config.Bind("Display", "HudMode", HudMode.Both,
                "Choose Both, LedgerOnly, StripOnly, or Hidden. The ledger opens with the game's details control.");
            activityOnly = config.Bind("Display", "ActivityOnly", false,
                "In the ledger, show only resources with observed gains, spending, or a balance change for the selected day.");
            highContrast = config.Bind("Display", "HighContrast", false,
                "Use a darker background and brighter text and accents in both HUD views.");
            const string section = "Resource Groups";
            materials = config.Bind(section, "Materials", true, "Show Materials in the ledger.");
            foodAndSupplies = config.Bind(section, "FoodAndSupplies", true, "Show Food and Supplies in the ledger.");
            currency = config.Bind(section, "Currency", true, "Show Currency in the ledger.");
            progression = config.Bind(section, "Progression", true, "Show Progression in the ledger.");
        }

        internal bool AllowsLedger => showOverlay.Value && (mode.Value == HudMode.Both || mode.Value == HudMode.LedgerOnly);
        internal bool AllowsStrip => showOverlay.Value && (mode.Value == HudMode.Both || mode.Value == HudMode.StripOnly);
        internal bool HighContrast => highContrast.Value;

        internal LedgerFilter Filter => new LedgerFilter(
            (materials.Value ? ResourceGroups.Materials : ResourceGroups.None) |
            (foodAndSupplies.Value ? ResourceGroups.FoodAndSupplies : ResourceGroups.None) |
            (currency.Value ? ResourceGroups.Currency : ResourceGroups.None) |
            (progression.Value ? ResourceGroups.Progression : ResourceGroups.None), activityOnly.Value);
    }
}
