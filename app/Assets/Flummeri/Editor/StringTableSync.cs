using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Flummeri.Editor
{
    /// <summary>
    /// Makes the Localization <c>UI</c> string table match
    /// <c>Localization/UI.en.csv</c> (columns <c>key,en</c>), the readable
    /// source of the English strings. Creates the Localization settings and
    /// the English locale the first time. Keys missing from the CSV are removed.
    /// </summary>
    public static class StringTableSync
    {
        public const string TableName = "UI";
        const string Folder = "Assets/Flummeri/Localization";
        const string CsvPath = Folder + "/UI.en.csv";

        [MenuItem("FLUMMERI/Setup/Sync UI strings from CSV")]
        public static void Sync()
        {
            var settings = EnsureSettings();
            var english = EnsureLocale(settings);
            var collection = LocalizationEditorSettings.GetStringTableCollection(TableName)
                ?? LocalizationEditorSettings.CreateStringTableCollection(TableName, Folder);
            var table = (StringTable)collection.GetTable(english.Identifier);

            var rows = ReadCsv(File.ReadAllText(CsvPath));
            foreach (var row in rows)
            {
                table.AddEntry(row.Key, row.Value);
            }

            var stale = collection.SharedData.Entries.Select(e => e.Key).Where(k => !rows.ContainsKey(k)).ToArray();
            foreach (var key in stale)
            {
                collection.SharedData.RemoveKey(key);
            }

            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FLUMMERI] UI strings: {rows.Count} keys, {stale.Length} removed.");
        }

        static LocalizationSettings EnsureSettings()
        {
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings != null)
            {
                return settings;
            }

            settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            AssetDatabase.CreateAsset(settings, Folder + "/Localization Settings.asset");
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            return settings;
        }

        static Locale EnsureLocale(LocalizationSettings settings)
        {
            var existing = LocalizationEditorSettings.GetLocales().FirstOrDefault(l => l.Identifier.Code == "en");
            if (existing != null)
            {
                return existing;
            }

            var locale = Locale.CreateLocale(new LocaleIdentifier("en"));
            AssetDatabase.CreateAsset(locale, Folder + "/English (en).asset");
            LocalizationEditorSettings.AddLocale(locale);
            return locale;
        }

        /// <summary>Two columns, RFC 4180 quoting; the first row is the header.</summary>
        static Dictionary<string, string> ReadCsv(string text)
        {
            var rows = new Dictionary<string, string>();
            foreach (var fields in ParseRecords(text).Skip(1))
            {
                if (fields.Count >= 2 && fields[0].Length > 0)
                {
                    rows[fields[0]] = fields[1];
                }
            }

            return rows;
        }

        static IEnumerable<List<string>> ParseRecords(string text)
        {
            var fields = new List<string>();
            var field = new StringBuilder();
            var quoted = false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else if (c == '"') quoted = false;
                    else field.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { fields.Add(field.ToString()); field.Clear(); }
                else if (c == '\n')
                {
                    fields.Add(field.ToString().TrimEnd('\r'));
                    field.Clear();
                    yield return fields;
                    fields = new List<string>();
                }
                else field.Append(c);
            }

            if (field.Length > 0 || fields.Count > 0)
            {
                fields.Add(field.ToString().TrimEnd('\r'));
                yield return fields;
            }
        }
    }
}
