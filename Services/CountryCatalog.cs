using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using WallpaperJournal.Models;

namespace WallpaperJournal.Services
{
    public static class CountryCatalog
    {
        private static readonly CountryAlias[] Countries =
        {
            new CountryAlias("中国", "中国", "China", "中华人民共和国"),
            new CountryAlias("日本", "日本", "Japan"),
            new CountryAlias("韩国", "韩国", "South Korea", "Korea"),
            new CountryAlias("朝鲜", "朝鲜", "North Korea"),
            new CountryAlias("蒙古", "蒙古", "Mongolia"),
            new CountryAlias("越南", "越南", "Vietnam", "Viet Nam"),
            new CountryAlias("老挝", "老挝", "Laos"),
            new CountryAlias("柬埔寨", "柬埔寨", "Cambodia"),
            new CountryAlias("泰国", "泰国", "Thailand"),
            new CountryAlias("缅甸", "缅甸", "Myanmar"),
            new CountryAlias("马来西亚", "马来西亚", "Malaysia"),
            new CountryAlias("新加坡", "新加坡", "Singapore"),
            new CountryAlias("印度尼西亚", "印度尼西亚", "印尼", "Indonesia"),
            new CountryAlias("菲律宾", "菲律宾", "Philippines"),
            new CountryAlias("文莱", "文莱", "Brunei"),
            new CountryAlias("东帝汶", "东帝汶", "Timor-Leste"),
            new CountryAlias("印度", "印度", "India"),
            new CountryAlias("尼泊尔", "尼泊尔", "Nepal"),
            new CountryAlias("不丹", "不丹", "Bhutan"),
            new CountryAlias("孟加拉国", "孟加拉国", "孟加拉", "Bangladesh"),
            new CountryAlias("斯里兰卡", "斯里兰卡", "Sri Lanka"),
            new CountryAlias("马尔代夫", "马尔代夫", "Maldives"),
            new CountryAlias("巴基斯坦", "巴基斯坦", "Pakistan"),
            new CountryAlias("阿富汗", "阿富汗", "Afghanistan"),
            new CountryAlias("伊朗", "伊朗", "Iran"),
            new CountryAlias("伊拉克", "伊拉克", "Iraq"),
            new CountryAlias("土耳其", "土耳其", "Turkey", "Türkiye"),
            new CountryAlias("以色列", "以色列", "Israel"),
            new CountryAlias("约旦", "约旦", "Jordan"),
            new CountryAlias("黎巴嫩", "黎巴嫩", "Lebanon"),
            new CountryAlias("沙特阿拉伯", "沙特阿拉伯", "沙特", "Saudi Arabia"),
            new CountryAlias("阿联酋", "阿联酋", "阿拉伯联合酋长国", "United Arab Emirates", "UAE"),
            new CountryAlias("卡塔尔", "卡塔尔", "Qatar"),
            new CountryAlias("阿曼", "阿曼", "Oman"),
            new CountryAlias("也门", "也门", "Yemen"),
            new CountryAlias("哈萨克斯坦", "哈萨克斯坦", "Kazakhstan"),
            new CountryAlias("乌兹别克斯坦", "乌兹别克斯坦", "Uzbekistan"),
            new CountryAlias("吉尔吉斯斯坦", "吉尔吉斯斯坦", "Kyrgyzstan"),
            new CountryAlias("塔吉克斯坦", "塔吉克斯坦", "Tajikistan"),
            new CountryAlias("土库曼斯坦", "土库曼斯坦", "Turkmenistan"),
            new CountryAlias("俄罗斯", "俄罗斯", "Russia"),
            new CountryAlias("乌克兰", "乌克兰", "Ukraine"),
            new CountryAlias("白俄罗斯", "白俄罗斯", "Belarus"),
            new CountryAlias("波兰", "波兰", "Poland"),
            new CountryAlias("德国", "德国", "Germany"),
            new CountryAlias("法国", "法国", "France"),
            new CountryAlias("英国", "英国", "英格兰", "苏格兰", "威尔士", "北爱尔兰", "United Kingdom", "UK", "England", "Scotland", "Wales"),
            new CountryAlias("爱尔兰", "爱尔兰", "Ireland"),
            new CountryAlias("荷兰", "荷兰", "Netherlands"),
            new CountryAlias("比利时", "比利时", "Belgium"),
            new CountryAlias("卢森堡", "卢森堡", "Luxembourg"),
            new CountryAlias("瑞士", "瑞士", "Switzerland"),
            new CountryAlias("奥地利", "奥地利", "Austria"),
            new CountryAlias("意大利", "意大利", "Italy"),
            new CountryAlias("西班牙", "西班牙", "Spain"),
            new CountryAlias("葡萄牙", "葡萄牙", "Portugal"),
            new CountryAlias("希腊", "希腊", "Greece"),
            new CountryAlias("挪威", "挪威", "Norway"),
            new CountryAlias("瑞典", "瑞典", "Sweden"),
            new CountryAlias("芬兰", "芬兰", "Finland"),
            new CountryAlias("丹麦", "丹麦", "Denmark"),
            new CountryAlias("冰岛", "冰岛", "Iceland"),
            new CountryAlias("捷克", "捷克", "Czechia", "Czech Republic"),
            new CountryAlias("斯洛伐克", "斯洛伐克", "Slovakia"),
            new CountryAlias("匈牙利", "匈牙利", "Hungary"),
            new CountryAlias("罗马尼亚", "罗马尼亚", "Romania"),
            new CountryAlias("保加利亚", "保加利亚", "Bulgaria"),
            new CountryAlias("克罗地亚", "克罗地亚", "Croatia"),
            new CountryAlias("斯洛文尼亚", "斯洛文尼亚", "Slovenia"),
            new CountryAlias("塞尔维亚", "塞尔维亚", "Serbia"),
            new CountryAlias("波黑", "波黑", "波斯尼亚和黑塞哥维那", "Bosnia and Herzegovina"),
            new CountryAlias("黑山", "黑山", "Montenegro"),
            new CountryAlias("阿尔巴尼亚", "阿尔巴尼亚", "Albania"),
            new CountryAlias("北马其顿", "北马其顿", "North Macedonia"),
            new CountryAlias("爱沙尼亚", "爱沙尼亚", "Estonia"),
            new CountryAlias("拉脱维亚", "拉脱维亚", "Latvia"),
            new CountryAlias("立陶宛", "立陶宛", "Lithuania"),
            new CountryAlias("美国", "美国", "夏威夷", "阿拉斯加", "United States", "USA", "United States of America"),
            new CountryAlias("加拿大", "加拿大", "Canada"),
            new CountryAlias("墨西哥", "墨西哥", "Mexico"),
            new CountryAlias("巴西", "巴西", "Brazil"),
            new CountryAlias("阿根廷", "阿根廷", "Argentina"),
            new CountryAlias("智利", "智利", "Chile"),
            new CountryAlias("秘鲁", "秘鲁", "Peru"),
            new CountryAlias("哥伦比亚", "哥伦比亚", "Colombia"),
            new CountryAlias("委内瑞拉", "委内瑞拉", "Venezuela"),
            new CountryAlias("厄瓜多尔", "厄瓜多尔", "Ecuador"),
            new CountryAlias("玻利维亚", "玻利维亚", "Bolivia"),
            new CountryAlias("乌拉圭", "乌拉圭", "Uruguay"),
            new CountryAlias("巴拉圭", "巴拉圭", "Paraguay"),
            new CountryAlias("古巴", "古巴", "Cuba"),
            new CountryAlias("牙买加", "牙买加", "Jamaica"),
            new CountryAlias("澳大利亚", "澳大利亚", "澳洲", "Australia", "昆士兰州", "圣灵群岛", "白天堂海滩", "大堡礁", "Queensland", "Whitehaven Beach"),
            new CountryAlias("新西兰", "新西兰", "New Zealand"),
            new CountryAlias("南非", "南非", "South Africa"),
            new CountryAlias("埃及", "埃及", "Egypt"),
            new CountryAlias("摩洛哥", "摩洛哥", "Morocco"),
            new CountryAlias("突尼斯", "突尼斯", "Tunisia"),
            new CountryAlias("阿尔及利亚", "阿尔及利亚", "Algeria"),
            new CountryAlias("肯尼亚", "肯尼亚", "Kenya"),
            new CountryAlias("坦桑尼亚", "坦桑尼亚", "Tanzania"),
            new CountryAlias("埃塞俄比亚", "埃塞俄比亚", "Ethiopia"),
            new CountryAlias("纳米比亚", "纳米比亚", "Namibia"),
            new CountryAlias("博茨瓦纳", "博茨瓦纳", "Botswana"),
            new CountryAlias("津巴布韦", "津巴布韦", "Zimbabwe"),
            new CountryAlias("马达加斯加", "马达加斯加", "Madagascar"),
            new CountryAlias("毛里求斯", "毛里求斯", "Mauritius"),
            new CountryAlias("塞舌尔", "塞舌尔", "Seychelles")
        };

        public const string Unknown = "其他国家";

        private static readonly Dictionary<string,string> Aliases = Countries
            .SelectMany(c => c.Aliases.Select(a => new { Alias = a, c.Name }))
            .ToDictionary(a => a.Alias, a => a.Name, StringComparer.OrdinalIgnoreCase);

        // Prefer the full name, e.g. 印度尼西亚 before 印度, and avoid UK inside Ukraine.
        private static readonly Regex CountryPattern = new Regex(
            string.Join("|", Aliases.Keys.OrderByDescending(a => a.Length).Select(a =>
                a[0] < 128 ? @"(?<![a-z])" + Regex.Escape(a) + @"(?![a-z])" : Regex.Escape(a))),
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static string ReadCountry(string text)
        {
            string single = null;
            bool ambiguous = false;
            foreach (Match match in CountryPattern.Matches(text ?? string.Empty))
            {
                string name = Aliases[match.Value];
                int start = Math.Max(0, match.Index - 10);
                string prefix = text.Substring(start, match.Index - start);
                if (Regex.IsMatch(prefix, @"(?:位于|坐落于|拍摄于|摄于|拍自|地处|取景于|located in|taken in)\s*$", RegexOptions.IgnoreCase))
                    return name;
                if (single != null && single != name) ambiguous = true;
                single = name;
            }
            return ambiguous ? null : single;
        }

        private static Place FindCityInStory(string story, string country)
        {
            if (string.IsNullOrWhiteSpace(story)) return null;
            // Limit city lookup to location phrases to avoid matching ordinary words in prose.
            foreach (Match m in Regex.Matches(story, @"(?:位于|坐落于|拍摄于|摄于|拍自|地处|取景于|located in |taken in )([^，。！？；、（）,\r\n.]{2,35})", RegexOptions.IgnoreCase))
            {
                Place place = FindCity(m.Groups[1].Value, country);
                if (place != null) return place;
            }
            // In free prose require a unique city in the identified country,
            // or a bilingual match. Never choose between two unrelated cities.
            var matches = new List<Place>();
            foreach (var city in cities.Value)
            {
                if (country != Unknown && city.Country != country) continue;
                if (city.Name == city.Country || city.Name.Length < 2 || city.Name[0] < 0x4e00) continue;
                bool chinese = story.Contains(city.Name) && !(city.Name == "京都" && story.Contains("东京都"));
                if (!chinese && country == Unknown) continue;
                bool english = city.English.Length >= 4 &&
                    story.IndexOf(city.English, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    Regex.IsMatch(story, @"(?<![a-z])" + Regex.Escape(city.English) + @"(?![a-z])", RegexOptions.IgnoreCase);
                if ((chinese && english) || (country != Unknown && (english || (chinese && city.Name.Length >= 3))))
                    matches.Add(city);
            }
            return matches.Count == 1 ? matches[0] : null;
        }

        internal sealed class Resolution
        {
            public string Title, Location, Story, SourceUrl, Country;
            public Place Place;
        }

        private static readonly ConditionalWeakTable<WallpaperRecord, Resolution> Cache =
            new ConditionalWeakTable<WallpaperRecord, Resolution>();

        internal static IEnumerable<string> CountryNames { get { return Countries.Select(c => c.Name); } }
        internal static IEnumerable<string> CityNames(string country)
        {
            return cities.Value.Where(p => p.Country == country).Select(p => p.DisplayName).Distinct().OrderBy(n => n);
        }

        internal static Resolution Resolve(WallpaperRecord record)
        {
            if (record.CountryOverride != null)
            {
                string nation = string.IsNullOrWhiteSpace(record.CountryOverride) ? Unknown : ReadCountry(record.CountryOverride) ?? record.CountryOverride;
                string city = record.CityOverride ?? "";
                string site = record.SiteOverride ?? "";
                Place custom = null;
                if (record.PinX >= 0 && record.PinX <= 1200 && record.PinY >= 0 && record.PinY <= 530)
                {
                    custom = new Place(nation, site != "" ? site : city != "" ? city : nation == Unknown ? "手动标记" : nation, "", 0, 0)
                        { Position = new Point(record.PinX.Value, record.PinY.Value) };
                }
                else
                {
                    if (city.Length > 0 || site.Length > 0)
                        custom = Locate(new WallpaperRecord { Title = nation + " " + city + " " + site }, nation);
                    if (custom != null && nation != Unknown && custom.Country != nation) custom = null;
                    if (custom == null) centers.Value.TryGetValue(nation, out custom);
                }
                return new Resolution { Country = custom == null ? nation : custom.Country, Place = custom };
            }
            var result = Cache.GetValue(record, key => new Resolution());
            if (result.Country != null && result.Title == record.Title && result.Location == record.Location &&
                result.Story == record.Story && result.SourceUrl == record.SourceUrl) return result;
            result.Title = record.Title;
            result.Location = record.Location;
            result.Story = record.Story;
            result.SourceUrl = record.SourceUrl;
            string primary = ReadCountry(record.Location) ?? ReadCountry(record.Title);
            string country = primary ?? ReadCountry(record.Story) ?? Unknown;
            result.Place = Locate(record, country);
            if (primary != null && result.Place != null && result.Place.Country != primary)
                result.Place = null;
            if (result.Place == null && country != Unknown)
                centers.Value.TryGetValue(country, out result.Place);
            result.Country = result.Place == null ? country : result.Place.Country;
            return result;
        }

        public static string DetectCountry(WallpaperRecord record)
        {
            return record == null ? Unknown : Resolve(record).Country;
        }

        internal class Place
        {
            public string Country, Name, English;
            public Point Position;
            public bool CountryOnly;
            public string Landmark;
            public string DisplayName { get { return CountryOnly ? L.T(Country) : L.IsEnglish && !string.IsNullOrEmpty(English) ? English : L.T(Name); } }
            public string Label { get { return CountryOnly ? DisplayName + L.T(" · 国家级定位") : DisplayName; } }
            public string Description
            {
                get
                {
                    if (CountryOnly) return Label + L.T("（参考位置，非拍摄地点）");
                    return L.T(Country) + " · " + DisplayName + (Landmark == null ? L.T("（近似位置）") : " · " + L.T(Landmark));
                }
            }
            public Place(string country, string name, string english, double lon, double lat)
            {
                Country = country;
                Name = name;
                English = english;
                // Same projection and crop as the 1200 x 530 paper atlas.
                Position = new Point(600 + 3.24 * lon * Math.Cos(lat * Math.PI / 180 * .62), 310 - lat * 3.42);
            }
        }

        // Reference points derived from the main land polygons in design-demos/atlas.json.
        private static readonly Lazy<Dictionary<string, Place>> centers =
            new Lazy<Dictionary<string, Place>>(ReadCenters);

        private static Dictionary<string, Place> ReadCenters()
        {
            var points = new Dictionary<string, Place>();
            using (var reader = new StreamReader(typeof(CountryCatalog).Assembly.GetManifestResourceStream("CountryCenters")))
            {
                string row;
                while ((row = reader.ReadLine()) != null)
                {
                    var fields = row.Split('\t');
                    points.Add(fields[0], new Place(fields[0], fields[0], "",
                        double.Parse(fields[1], CultureInfo.InvariantCulture),
                        double.Parse(fields[2], CultureInfo.InvariantCulture)) { CountryOnly = true });
                }
            }
            return points;
        }

        private static readonly Lazy<List<Place>> cities = new Lazy<List<Place>>(ReadCities);
        private static List<Place> ReadCities()
        {
            var result = new List<Place>();
            using (var reader = new StreamReader(typeof(CountryCatalog).Assembly.GetManifestResourceStream("WorldCities")))
            {
                string row;
                while ((row = reader.ReadLine()) != null)
                {
                    string[] f = row.Split('\t');
                    result.Add(new Place(f[0], f[1], f[2], double.Parse(f[3], CultureInfo.InvariantCulture),
                        double.Parse(f[4], CultureInfo.InvariantCulture)));
                }
            }
            return result;
        }

        private static Place Locate(WallpaperRecord item, string country)
        {
            string title = item.Title + " " + item.Location;
            string source = System.Net.WebUtility.UrlDecode(string.Join(" ",
                Regex.Matches(item.SourceUrl ?? "", @"[?&](?:spotlightid|q)=([^&#]+)", RegexOptions.IgnoreCase)
                    .Cast<Match>().Select(m => m.Groups[1].Value)));
            string hint = title + " " + source;
            if (hint.IndexOf("SamuelBeckettBridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                Regex.IsMatch(hint + " " + item.Story, @"塞缪尔[· ]?贝克特桥|Samuel Beckett Bridge", RegexOptions.IgnoreCase))
                return new Place("爱尔兰", "都柏林", "", -6.24218, 53.34768) { Landmark = "塞缪尔·贝克特桥" };
            if (hint.Contains("DS_TorresLenticularCloud")) return new Place("智利","智利南部","",-73,-51);
            if (hint.Contains("白天堂海滩") || hint.Contains("DS_Whitehaven")) return new Place("澳大利亚","白天堂海滩","",149.04,-20.28);
            if (hint.Contains("博尔米奥") || hint.Contains("BormioItaly")) return new Place("意大利","博尔米奥","",10.37,46.47);
            if (hint.Contains("西班牙") && hint.Contains("隆达") || hint.Contains("ParadordeRonda")) return new Place("西班牙","隆达","",-5.16,36.74);
            if (hint.Contains("佩尼达岛") || hint.Contains("努萨伯尼达岛") || hint.Contains("NusaPenida")) return new Place("印度尼西亚","佩尼达岛","",115.54,-8.73);
            if (hint.Contains("嵯峨野竹林") || hint.Contains("BambooForestArashiyama")) return new Place("日本","京都","",135.67,35.017);
            // Country names alone must not match a city embedded in the name.
            if (country != Unknown) hint = CountryPattern.Replace(hint, " ");
            return FindCity(hint, country) ?? FindCityInStory(item.Story, country);
        }
        private static Place FindCity(string hint, string country)
        {
            var words = new HashSet<string>(System.Text.RegularExpressions.Regex.Split(hint, @"[^a-zA-ZÀ-ž]+"),StringComparer.OrdinalIgnoreCase);
            Place best = null;
            int score = 0;
            foreach (Place city in cities.Value)
            {
                if (country != Unknown && city.Country != country) continue;
                int length = 0;
                if (city.Name.Length >= 2 && city.Name[0] >= 0x4e00 && city.Name != city.Country &&
                    hint.Contains(city.Name) && !(city.Name == "京都" && hint.Contains("东京都")))
                    length = city.Name.Length;
                if (city.English.Length >= 4 && (words.Contains(city.English) ||
                    (city.English.Contains(" ") && hint.IndexOf(city.English,StringComparison.OrdinalIgnoreCase)>=0)))
                    length = city.English.Length;
                if (length > score) { best = city; score = length; }
                else if (length > 0 && length == score && best != null && best.Position != city.Position) best = null;
            }
            return best;
        }

        public static IList<CountryCount> CountCountries(IEnumerable<WallpaperRecord> records)
        {
            return records
                .GroupBy(DetectCountry)
                .Select(group => new CountryCount(group.Key, group.Count()))
                .OrderByDescending(item => item.Count)
                .ThenBy(item => item.Name, StringComparer.CurrentCulture)
                .ToList();
        }

        private sealed class CountryAlias
        {
            public CountryAlias(string name, params string[] aliases)
            {
                Name = name;
                Aliases = aliases;
            }

            public string Name { get; private set; }

            public string[] Aliases { get; private set; }
        }
    }

    public sealed class CountryCount
    {
        public CountryCount(string name, int count)
        {
            Name = name;
            Count = count;
        }

        public string Name { get; private set; }

        public int Count { get; private set; }

        public string DisplayText
        {
            get { return string.Format(L.IsEnglish ? "{0} ({1})" : "{0}（{1}）", L.T(Name), Count); }
        }
    }
}

