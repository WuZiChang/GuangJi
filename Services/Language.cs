using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows;

namespace WallpaperJournal
{
    internal static class L
    {
        static readonly Dictionary<string,string> translations = new Dictionary<string,string>();
        static readonly Dictionary<string,string> countryKeys = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        // Each entry has a stable XAML key and a pair of Simplified Chinese and English strings.
        static readonly Dictionary<string,string[]> rows;
        static bool initialized;
        public static bool IsEnglish { get; private set; }

        static L()
        {
            using (var reader = new StreamReader(typeof(L).Assembly.GetManifestResourceStream("Language.json")))
                rows = new JavaScriptSerializer().Deserialize<Dictionary<string,string[]>>(reader.ReadToEnd());
            foreach (var row in rows.Values) translations[row[0]] = row[1];
            foreach (var key in Services.CountryCatalog.CountryNames) countryKeys[English(key)] = key;
        }

        public static string English(string key)
        {
            string value;
            return key != null && translations.TryGetValue(key, out value) ? value : key;
        }

        public static string Count(int count, string key, string singular)
        {
            return IsEnglish && count == 1 ? singular : T(key);
        }

        public static string T(string key) { return IsEnglish ? English(key) : key; }

        public static string CountryKey(string country)
        {
            string key;
            return country != null && countryKeys.TryGetValue(country, out key) ? key : country;
        }

        public static string Source(string name)
        {
            foreach (var key in new[]{"个人摄影","本地图片","桌面壁纸","必应壁纸","其他"})
                if (name == key || name == English(key)) return T(key);
            return name;
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern ushort GetUserDefaultUILanguage();

        internal static bool UsesEnglish(string mode, int windowsLanguage)
        {
            return mode == "en" || (mode != "zh" && (windowsLanguage & 0x3ff) != 4);
        }

        public static bool Set(string mode)
        {
            // Use the Windows display language even when the host process overrides CurrentUICulture.
            bool english = UsesEnglish(mode, GetUserDefaultUILanguage());
            if (initialized && english == IsEnglish) return false;
            var resources = new ResourceDictionary();
            foreach (var row in rows) resources[row.Key] = row.Value[english ? 1 : 0];
            resources["UiLocale"] = System.Windows.Markup.XmlLanguage.GetLanguage(english ? "en-US" : "zh-CN");
            resources["UiMap"] = new System.Windows.Media.Imaging.BitmapImage(
                new Uri("pack://application:,,,/" + (english ? "Map-en.png" : "Map.png")));
            var dictionaries = Application.Current.Resources.MergedDictionaries;
            IsEnglish = english;
            initialized = true;
            dictionaries.Add(resources);
            if (current != null) dictionaries.Remove(current);
            current = resources;
            return true;
        }
        static ResourceDictionary current;
    }
}
