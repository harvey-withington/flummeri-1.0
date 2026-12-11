using System.Threading.Tasks;
using UnityEngine.Localization.Settings;

namespace Flummeri.UI.Localization
{
    /// <summary>
    /// Text from the Localization <c>UI</c> table (source: Localization/UI.en.csv).
    /// Call <see cref="InitializeAsync"/> once at startup; after that lookups
    /// are synchronous. Arguments fill <c>{0}</c>, <c>{1}</c>…
    /// </summary>
    public static class Strings
    {
        public const string Table = "UI";

        public static async Task InitializeAsync()
        {
            await LocalizationSettings.InitializationOperation.Task;
            await LocalizationSettings.StringDatabase.GetTableAsync(Table).Task;
        }

        public static string Get(string key, params object[] arguments) =>
            LocalizationSettings.StringDatabase.GetLocalizedString(Table, key, arguments);
    }
}
