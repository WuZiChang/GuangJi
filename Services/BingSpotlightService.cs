using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using WallpaperJournal.Models;

namespace WallpaperJournal.Services
{
    public sealed class BingSpotlightService
    {
        private const string SpotlightUrlPrefix =
            "https://www.bing.com/spotlight?spotlightId=";

        private const string SpotlightResourcePrefix =
            "ms-resource://DesktopSpotlightAlias/Files/DesktopSpotlight/Assets/Images/";

        private static readonly Regex TitleRegex = new Regex(
            "id=\"btsl-heading-text\"[^>]*>.*?id=\"heading-url\"[^>]*>(?<value>.*?)</div>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex DescriptionRegex = new Regex(
            "class=\"btsl-description[^\"]*\"[^>]*>(?<value>.*?)</span>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex TagRegex = new Regex(
            "<[^>]+>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex WhitespaceRegex = new Regex(
            "\\s+",
            RegexOptions.Compiled);

        static BingSpotlightService()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public string LastError { get; private set; }

        public bool TryEnrich(WallpaperRecord record)
        {
            if (record == null)
            {
                return false;
            }

            SpotlightMetadata cachedMetadata;
            string cachedUrl;
            if (TryReadDesktopSpotlightMetadata(record.OriginalPath, out cachedUrl, out cachedMetadata))
            {
                record.Title = cachedMetadata.Title;
                record.Location = cachedMetadata.Title;
                record.Story = cachedMetadata.Description;
                record.Copyright = cachedMetadata.Copyright;
                record.SourceUrl = cachedUrl;
                record.Bilingual = null;
                record.BingPhotoId = null;
                return true;
            }

            string sourceUrl = record.SourceUrl;
            if (string.IsNullOrWhiteSpace(sourceUrl))
            {
                sourceUrl = FindWindowsSpotlightUrl(record.OriginalPath);
            }

            if (string.IsNullOrWhiteSpace(sourceUrl))
            {
                return false;
            }

            return TryEnrichFromUrl(record, sourceUrl);
        }

        public bool TryEnrichFromUrl(WallpaperRecord record, string sourceUrl)
        {
            LastError = string.Empty;

            if (record == null || string.IsNullOrWhiteSpace(sourceUrl))
            {
                LastError = L.T("链接为空。");
                return false;
            }

            try
            {
                string normalizedUrl = NormalizeSpotlightUrl(sourceUrl);
                if (!IsValidSpotlightUrl(normalizedUrl))
                {
                    LastError = L.T("不是有效的必应 Spotlight 链接。");
                    return false;
                }

                string canonicalUrl = BuildCanonicalSpotlightUrl(normalizedUrl);
                string html = DownloadPage(canonicalUrl);
                SpotlightMetadata metadata = ExtractMetadata(html);

                if (string.IsNullOrWhiteSpace(metadata.Title) &&
                    !string.Equals(
                        canonicalUrl,
                        normalizedUrl,
                        StringComparison.OrdinalIgnoreCase))
                {
                    html = DownloadPage(normalizedUrl);
                    metadata = ExtractMetadata(html);
                }

                if (string.IsNullOrWhiteSpace(metadata.Title) &&
                    string.IsNullOrWhiteSpace(metadata.Description))
                {
                    LastError = L.T("页面中没有找到标题或介绍。");
                    return false;
                }

                record.Title = metadata.Title;
                record.Location = metadata.Title;
                record.Story = metadata.Description;
                record.Copyright = metadata.Copyright;
                record.SourceUrl = canonicalUrl;
                record.Bilingual = null;
                record.BingPhotoId = null;
                try { record.BingPhotoId = BingStories.ImageId(MainWindow.FindBingImage(new Uri(canonicalUrl), html)); }
                catch (InvalidDataException) { /* Some pages only offer text. */ }
                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                return false;
            }
        }

        public string FindWindowsSpotlightUrl(string originalPath)
        {
            if (string.IsNullOrWhiteSpace(originalPath))
            {
                return string.Empty;
            }

            string cachedUrl;
            SpotlightMetadata cachedMetadata;
            if (TryReadDesktopSpotlightMetadata(originalPath, out cachedUrl, out cachedMetadata))
            {
                return cachedUrl;
            }

            string fileName = Path.GetFileName(originalPath);
            if (!fileName.StartsWith("image_", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            string windowsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string resourcesFile = Path.Combine(
                windowsDirectory,
                "SystemApps",
                "MicrosoftWindows.Client.CBS_cw5n1h2txyewy",
                "resources.pri");

            if (!File.Exists(resourcesFile))
            {
                return string.Empty;
            }

            try
            {
                string content = Encoding.UTF8.GetString(File.ReadAllBytes(resourcesFile));
                string resourcePath = SpotlightResourcePrefix + fileName;
                int searchStart = 0;

                while (searchStart < content.Length)
                {
                    int resourceIndex = content.IndexOf(
                        resourcePath,
                        searchStart,
                        StringComparison.OrdinalIgnoreCase);

                    if (resourceIndex < 0)
                    {
                        break;
                    }

                    int nextResourceIndex = content.IndexOf(
                        SpotlightResourcePrefix,
                        resourceIndex + resourcePath.Length,
                        StringComparison.OrdinalIgnoreCase);

                    if (nextResourceIndex < 0)
                    {
                        nextResourceIndex = content.Length;
                    }

                    string url = FindUrlBetween(
                        content,
                        resourceIndex + resourcePath.Length,
                        nextResourceIndex);

                    if (!string.IsNullOrWhiteSpace(url) && IsValidSpotlightUrl(url))
                    {
                        return url;
                    }

                    searchStart = resourceIndex + resourcePath.Length;
                }
            }
            catch
            {
            }

            return string.Empty;
        }

        private static bool TryReadDesktopSpotlightMetadata(
            string originalPath,
            out string sourceUrl,
            out SpotlightMetadata metadata)
        {
            sourceUrl = string.Empty;
            metadata = null;
            if (string.IsNullOrWhiteSpace(originalPath))
            {
                return false;
            }

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\DesktopSpotlight\Creatives"))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    object jsonValue = key.GetValue("Creatives");
                    string json = jsonValue as string;
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        return false;
                    }

                    object root = new JavaScriptSerializer().DeserializeObject(json);
                    Dictionary<string, object> creative = FindCreativeForAsset(
                        root,
                        originalPath);
                    if (creative == null)
                    {
                        return false;
                    }

                    object uriValue;
                    if (!creative.TryGetValue("ctaUri", out uriValue))
                    {
                        return false;
                    }

                    string normalizedUrl = NormalizeSpotlightUrl(Convert.ToString(uriValue));
                    if (!IsValidSpotlightUrl(normalizedUrl))
                    {
                        return false;
                    }

                    sourceUrl = BuildCanonicalSpotlightUrl(normalizedUrl);
                    metadata = new SpotlightMetadata
                    {
                        Title = GetString(creative, "title"),
                        Description = GetString(creative, "description"),
                        Copyright = GetString(creative, "copyright")
                    };
                    return !string.IsNullOrWhiteSpace(sourceUrl);
                }
            }
            catch
            {
                return false;
            }
        }

        private static Dictionary<string, object> FindCreativeForAsset(
            object value,
            string originalPath)
        {
            Dictionary<string, object> dictionary = value as Dictionary<string, object>;
            if (dictionary != null)
            {
                if (ContainsAsset(dictionary, originalPath))
                {
                    object uriValue;
                    if (dictionary.TryGetValue("ctaUri", out uriValue) &&
                        !string.IsNullOrWhiteSpace(Convert.ToString(uriValue)))
                    {
                        return dictionary;
                    }
                }

                foreach (object child in dictionary.Values)
                {
                    Dictionary<string, object> result = FindCreativeForAsset(child, originalPath);
                    if (result != null)
                    {
                        return result;
                    }
                }
            }

            IList list = value as IList;
            if (list != null)
            {
                foreach (object child in list)
                {
                    Dictionary<string, object> result = FindCreativeForAsset(child, originalPath);
                    if (result != null)
                    {
                        return result;
                    }
                }
            }

            return null;
        }

        private static bool ContainsAsset(Dictionary<string, object> value, string originalPath)
        {
            foreach (KeyValuePair<string, object> pair in value)
            {
                if (pair.Key.Equals("asset", StringComparison.OrdinalIgnoreCase))
                {
                    string assetPath = Convert.ToString(pair.Value);
                    if (PathsEqual(assetPath, originalPath))
                    {
                        return true;
                    }
                }

                Dictionary<string, object> childDictionary = pair.Value as Dictionary<string, object>;
                if (childDictionary != null && ContainsAsset(childDictionary, originalPath))
                {
                    return true;
                }

                IList childList = pair.Value as IList;
                if (childList != null)
                {
                    foreach (object child in childList)
                    {
                        Dictionary<string, object> nested = child as Dictionary<string, object>;
                        if (nested != null && ContainsAsset(nested, originalPath))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool PathsEqual(string left, string right)
        {
            try
            {
                return string.Equals(
                    Path.GetFullPath(left ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar),
                    Path.GetFullPath(right ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static string GetString(Dictionary<string, object> value, string key)
        {
            object result;
            return value.TryGetValue(key, out result) ? Convert.ToString(result) : string.Empty;
        }

        internal static SpotlightMetadata ExtractMetadata(string html)
        {
            SpotlightMetadata metadata = new SpotlightMetadata();
            Match titleMatch = TitleRegex.Match(html);
            Match descriptionMatch = DescriptionRegex.Match(html);

            if (titleMatch.Success)
            {
                metadata.Title = CleanText(titleMatch.Groups["value"].Value);
            }

            if (descriptionMatch.Success)
            {
                metadata.Description = CleanText(descriptionMatch.Groups["value"].Value);
            }

            return metadata;
        }

        internal static string DownloadPage(string url)
        {
            return DownloadLocalized(url, "zh-CN,zh;q=0.9,en;q=0.7", System.Threading.CancellationToken.None);
        }

        internal static string DownloadLocalized(string url, string language, System.Threading.CancellationToken token)
        {
            HttpClientHandler handler = new HttpClientHandler { UseCookies = false };
            handler.MaxAutomaticRedirections = 4;
            handler.AutomaticDecompression =
                DecompressionMethods.GZip | DecompressionMethods.Deflate;

            using (HttpClient client = new HttpClient(handler))
            {
                client.MaxResponseContentBufferSize = 12 * 1024 * 1024;
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.TryAddWithoutValidation(
                    "User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131 Safari/537.36");
                client.DefaultRequestHeaders.TryAddWithoutValidation(
                    "Accept-Language",
                    language);
                using (var response = client.GetAsync(url, token).GetAwaiter().GetResult())
                {
                    response.EnsureSuccessStatusCode();
                    return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                }
            }
        }

        private static string FindUrlBetween(string text, int start, int end)
        {
            if (end <= start)
            {
                return string.Empty;
            }

            int urlIndex = text.IndexOf(
                SpotlightUrlPrefix,
                start,
                end - start,
                StringComparison.OrdinalIgnoreCase);

            if (urlIndex < 0)
            {
                return string.Empty;
            }

            int urlEnd = urlIndex;
            while (urlEnd < end)
            {
                char value = text[urlEnd];
                if (value < ' ' ||
                    char.IsWhiteSpace(value) ||
                    value == '"' ||
                    value == '\'' ||
                    value == '<' ||
                    value == '>')
                {
                    break;
                }

                urlEnd++;
            }

            return text.Substring(urlIndex, urlEnd - urlIndex);
        }

        private static string NormalizeSpotlightUrl(string value)
        {
            string url = value.Trim();
            if (url.StartsWith("microsoft-edge:", StringComparison.OrdinalIgnoreCase))
            {
                url = url.Substring("microsoft-edge:".Length);
            }

            if (url.StartsWith("//", StringComparison.Ordinal))
            {
                url = "https:" + url;
            }

            return url;
        }

        private static bool IsValidSpotlightUrl(string value)
        {
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri))
            {
                return false;
            }

            return (uri.Host.Equals("bing.com", StringComparison.OrdinalIgnoreCase) ||
                    uri.Host.EndsWith(".bing.com", StringComparison.OrdinalIgnoreCase)) &&
                   uri.AbsolutePath.IndexOf(
                       "/spotlight",
                       StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static string BuildCanonicalSpotlightUrl(string value)
        {
            Match idMatch = Regex.Match(
                value,
                "(?:\\?|&)spotlightid=(?<value>[^&#]+)",
                RegexOptions.IgnoreCase);

            if (!idMatch.Success)
            {
                return value;
            }

            Match queryMatch = Regex.Match(
                value,
                "(?:\\?|&)q=(?<value>[^&#]*)",
                RegexOptions.IgnoreCase);

            string canonical =
                "https://cn.bing.com/spotlight?spotlightId=" +
                idMatch.Groups["value"].Value;

            if (queryMatch.Success && queryMatch.Groups["value"].Value.Length > 0)
            {
                canonical += "&q=" + queryMatch.Groups["value"].Value;
            }

            // Bing returns HTTP 400 for ID-only Spotlight URLs without a search term.
            if (!queryMatch.Success || queryMatch.Groups["value"].Value.Length == 0)
            {
                canonical += "&q=" + idMatch.Groups["value"].Value;
            }
            return canonical + "&FORM=MC13ER";
        }

        private static string CleanText(string value)
        {
            string withoutTags = TagRegex.Replace(value ?? string.Empty, " ");
            string decoded = WebUtility.HtmlDecode(withoutTags);
            return WhitespaceRegex.Replace(decoded, " ").Trim();
        }
    }

    public sealed class SpotlightMetadata
    {
        public string Title { get; set; }

        public string Description { get; set; }

        public string Copyright { get; set; }
    }
}
