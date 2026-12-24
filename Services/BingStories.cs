using System;
using System.Net;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using WallpaperJournal.Models;

namespace WallpaperJournal.Services
{
    // Persisted with its record, so archive export, restore and library moves include the pair.
    [DataContract]
    public sealed class BingStories
    {
        [DataMember] public string SpotlightId { get; set; }
        [DataMember] public string PhotoId { get; set; }
        [DataMember] public string ChineseTitle { get; set; }
        [DataMember] public string ChineseStory { get; set; }
        [DataMember] public string EnglishTitle { get; set; }
        [DataMember] public string EnglishStory { get; set; }

        internal static string IdFrom(string url)
        {
            Uri page;
            if (!Uri.TryCreate(url, UriKind.Absolute, out page) || page.Scheme != "https" ||
                !page.IsDefaultPort || page.UserInfo.Length != 0 ||
                !(page.Host == "bing.com" || page.Host.EndsWith(".bing.com", StringComparison.OrdinalIgnoreCase)) ||
                !page.AbsolutePath.TrimEnd('/').Equals("/spotlight", StringComparison.OrdinalIgnoreCase)) return null;
            var id = Regex.Match(page.Query, @"[?&]spotlightId=([a-z0-9_-]{1,160})(?:&|$)", RegexOptions.IgnoreCase);
            return id.Success ? id.Groups[1].Value : null;
        }

        internal static string ImageId(Uri image)
        {
            if (image == null || image.Scheme != "https" || !image.IsDefaultPort ||
                !(image.Host == "bing.com" || image.Host.EndsWith(".bing.com", StringComparison.OrdinalIgnoreCase)) ||
                image.AbsolutePath != "/th") return null;
            var match = Regex.Match(image.Query, @"[?&]id=([a-zA-Z0-9._-]{6,256})(?:&|$)");
            return match.Success ? match.Groups[1].Value : null;
        }

        internal bool Complete(string id)
        {
            return !string.IsNullOrEmpty(id) && SpotlightId == id && !string.IsNullOrEmpty(PhotoId) &&
                !string.IsNullOrWhiteSpace(ChineseTitle) && !string.IsNullOrWhiteSpace(ChineseStory) &&
                !string.IsNullOrWhiteSpace(EnglishTitle) && !string.IsNullOrWhiteSpace(EnglishStory);
        }

        static string Normalize(string value)
        {
            return Regex.Replace(WebUtility.HtmlDecode(value ?? ""), @"[\s\p{P}]+", "");
        }

        internal bool Matches(WallpaperRecord row)
        {
            if (!Complete(IdFrom(row.SourceUrl))) return false;
            if (!string.IsNullOrEmpty(row.BingPhotoId)) return row.BingPhotoId == PhotoId;
            // Older entries have no image ID. Require corroborating original text.
            string title = Normalize(row.Title), story = Normalize(row.Story);
            return (title.Length >= 2 && (title == Normalize(ChineseTitle) || title == Normalize(EnglishTitle))) ||
                   (story.Length >= 12 && (story == Normalize(ChineseStory) || story == Normalize(EnglishStory)));
        }

        internal static BingStories Fetch(string id, CancellationToken token)
        {
            if (string.IsNullOrEmpty(id) || !Regex.IsMatch(id, @"\A[a-zA-Z0-9_-]{1,160}\z")) return null;
            string common = ".bing.com/spotlight?spotlightId=" + id + "&q=" + id + "&FORM=MC13ER";
            string zh = "https://cn" + common + "&setlang=zh-CN&mkt=zh-CN&cc=CN";
            string en = "https://www" + common + "&setlang=en-US&mkt=en-US&cc=US";
            token.ThrowIfCancellationRequested();
            string first = BingSpotlightService.DownloadLocalized(zh, "zh-CN", token);
            token.ThrowIfCancellationRequested();
            string second = BingSpotlightService.DownloadLocalized(en, "en-US", token);
            return Parse(id, first, second);
        }

        internal static BingStories Parse(string id, string zh, string en)
        {
            var page = new Uri("https://www.bing.com/spotlight");
            var cn = BingSpotlightService.ExtractMetadata(zh);
            var us = BingSpotlightService.ExtractMetadata(en);
            if (!Regex.IsMatch(cn.Description ?? "", @"[一-鿿]") ||
                !Regex.IsMatch(us.Description ?? "", "[A-Za-z]{3}") ||
                Regex.IsMatch(us.Description + us.Title, @"[一-鿿]")) return null;
            string photo = ImageId(MainWindow.FindBingImage(page, zh));
            if (photo == null || photo != ImageId(MainWindow.FindBingImage(page, en))) return null;
            var result = new BingStories {
                SpotlightId = id, PhotoId = photo, ChineseTitle = cn.Title, ChineseStory = cn.Description,
                EnglishTitle = us.Title, EnglishStory = us.Description
            };
            return result.Complete(id) ? result : null;
        }
    }
}
