using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using WallpaperJournal.Models;
using WallpaperJournal.Services;

namespace WallpaperJournal
{
    public partial class InfoEditor : Window
    {
        private readonly WallpaperRecord original;
        private string startCountry, startCity, startSite, cityCountry;
        private Point? pin;
        internal WallpaperRecord Result;

        public InfoEditor(WallpaperRecord item)
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            original = item;
            Cover.ImageSource = MainWindow.SmallPhoto(item.ImagePath, 1100);
            FileLabel.Text = item.DisplayTitle;
            TitleInput.Text = item.DisplayTitle;
            var found = CountryCatalog.Resolve(item);
            var place = found.Place;
            Nation.ItemsSource = CountryCatalog.CountryNames.Select(L.T).OrderBy(n => n).ToList();
            Nation.Text = L.T(item.CountryOverride ?? (found.Country == CountryCatalog.Unknown ? "" : found.Country));
            UpdateCities(Nation.Text);
            City.Text = item.CityOverride ?? (place == null || place.CountryOnly ? "" : place.DisplayName);
            Site.Text = item.SiteOverride ?? (place == null ? null : place.Landmark) ??
                (item.Location == item.Title || item.Location == City.Text ? "" : item.Location ?? "");
            startCountry = Nation.Text;
            startCity = City.Text;
            startSite = Site.Text;
            Story.Text = item.DisplayStory ?? "";
            SourceInput.ItemsSource = new[] { L.T("个人摄影"), L.T("本地图片"), L.T("桌面壁纸"), L.T("必应壁纸"), L.T("其他") };
            SourceInput.Text = L.Source(item.SourceName) ?? (string.IsNullOrEmpty(item.SourceUrl) ? L.T("桌面壁纸") : L.T("必应壁纸"));
            Credit.Text = item.Copyright ?? "";
            if (item.PinX.HasValue && item.PinY.HasValue) pin = new Point(item.PinX.Value,item.PinY.Value);
            UpdatePin();
        }

        private void UpdateCities(string country)
        {
            if (country == cityCountry) return;
            cityCountry = country;
            City.ItemsSource = CountryCatalog.CityNames(L.CountryKey(country)).ToList();
            City.Text = "";
            if (startCountry != null)
            {
                Site.Clear();
                ClearPosition(null,null);
            }
        }

        private void NationChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Nation.SelectedItem != null) UpdateCities((string)Nation.SelectedItem);
        }

        private void NationLeft(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (!Nation.IsKeyboardFocusWithin) UpdateCities(Nation.Text.Trim());
        }

        private void DragInfo(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }
        private void InfoKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.S || Keyboard.Modifiers != ModifierKeys.Control) return;
            e.Handled = true;
            TitleInput.Focus();
            SaveInfo(sender,e);
        }
        private void TitleChanged(object sender, TextChangedEventArgs e)
        {
            if (Hint != null) Hint.Text = "";
        }

        private void ToggleMap(object sender, RoutedEventArgs e)
        {
            MapBox.Visibility = MapBox.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            MapSwitch.Content = MapBox.Visibility == Visibility.Visible ? L.T("收起地图") : L.T("在地图上选择位置");
            if (MapBox.Visibility == Visibility.Visible) { MapBox.UpdateLayout(); MapBox.BringIntoView(); }
        }

        private void PinPoint(object sender, MouseButtonEventArgs e)
        {
            pin = e.GetPosition((Canvas)sender);
            UpdatePin();
        }

        private void ClearPosition(object sender, RoutedEventArgs e)
        {
            pin = null;
            UpdatePin();
        }

        private void UpdatePin()
        {
            Dot.Visibility = ClearPin.Visibility = pin.HasValue ? Visibility.Visible : Visibility.Collapsed;
            PinLabel.Text = pin.HasValue ? L.T("已手动标记") : L.T("按地点自动定位");
            if (!pin.HasValue) return;
            Canvas.SetLeft(Dot,pin.Value.X-13);
            Canvas.SetTop(Dot,pin.Value.Y-13);
        }

        internal WallpaperRecord ReadInfo()
        {
            string country = Nation.Text.Trim(), city = City.Text.Trim(), site = Site.Text.Trim();
            var data = new WallpaperRecord { Id = original.Id, Title = TitleInput.Text.Trim(), Story = Story.Text.Trim(),
                Copyright = Credit.Text.Trim(), SourceName = SourceInput.Text.Trim() == L.Source(original.SourceName) ? original.SourceName : SourceInput.Text.Trim(), Location = original.Location,
                CountryOverride = original.CountryOverride, CityOverride = original.CityOverride, SiteOverride = original.SiteOverride,
                PinX = pin.HasValue ? (double?)pin.Value.X : null, PinY = pin.HasValue ? (double?)pin.Value.Y : null };
            if (country != startCountry || city != startCity || site != startSite || pin.HasValue || original.PinX.HasValue)
            {
                data.Location = string.Join(" · ", new[] {country,city,site}.Where(x => x.Length > 0));
                data.CountryOverride = data.Location.Length > 0 || pin.HasValue ? L.CountryKey(country) : null;
                data.CityOverride = city;
                data.SiteOverride = site;
            }
            return data;
        }

        private void SaveInfo(object sender, RoutedEventArgs e)
        {
            Result = ReadInfo();
            if (Result.Title.Length == 0) { Hint.Text = L.T("请填写壁纸标题"); TitleInput.Focus(); return; }
            DialogResult = true;
        }
    }

    public partial class MainWindow
    {
        private static bool SupportedPhoto(string file)
        {
            return new[] { ".jpg", ".jpeg", ".png", ".bmp" }.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);
        }

        private void GalleryDrag(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            e.Effects = isCapturing ? DragDropEffects.None : DragDropEffects.Copy;
            e.Handled = true;
        }

        private void GalleryDrop(object sender, DragEventArgs e)
        {
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths == null) return;
            e.Handled = true;
            ImportPhotos(paths,null);
        }

        private void PickWallpaperFiles(object sender, RoutedEventArgs e)
        {
            if (Busy()) return;
            var dialog = new OpenFileDialog { Title = L.T("从本地导入图片"), Multiselect = true,
                Filter = L.T("壁纸图片|*.jpg;*.jpeg;*.png;*.bmp") };
            if (dialog.ShowDialog(this) == true) ImportPhotos(dialog.FileNames,null);
        }

        private void ImportBingLink(object sender, RoutedEventArgs e)
        {
            if (Busy()) return;
            var dialog = new BingLinkDialog { Owner = this };
            dialog.ForImport();
            if (dialog.ShowDialog() == true) ImportPhotos(null,dialog.Link);
        }

        private void RevealImported(WallpaperRecord item)
        {
            if (item == null) return;
            ExitSelectionMode();
            activeCountry = null;
            SearchTextBox.Clear();
            ApplyRecords(item);
            RecentItemsScroll.ScrollToTop();
        }

        private async void ImportPhotos(string[] files, string link)
        {
            if (Busy()) return;
            isCapturing = true;
            ImportMenu.IsEnabled = CaptureDesktop.IsEnabled = false;
            int mode = prefs.Duplicate;
            int failed = 0, repeated = 0;
            var saved = new List<WallpaperRecord>();
            ShowStatus(link == null ? L.T("正在导入本地图片…") : L.T("正在读取必应壁纸…"), 90);
            try
            {
                await Task.Run(() =>
                {
                    if (link != null)
                    {
                        var result = DownloadBing(link,mode);
                        if (result.WasCreated) saved.Add(result.Record); else repeated++;
                        return;
                    }
                    foreach (var file in files)
                    {
                        try
                        {
                            if (!SupportedPhoto(file)) { failed++; continue; }
                            var metadata = new WallpaperRecord { Title = Path.GetFileNameWithoutExtension(file), SourceName = L.T("本地图片") };
                            var result = repository.ImportImage(file, mode, metadata);
                            if (result.WasCreated) saved.Add(result.Record); else repeated++;
                        }
                        catch (IOException) { failed++; }
                        catch (UnauthorizedAccessException) { failed++; }
                        catch (InvalidDataException) { failed++; }
                    }
                });
                foreach (var row in saved) records.Insert(0,row);
                RevealImported(saved.LastOrDefault());
                string message = L.T("已导入 ") + saved.Count + L.Count(saved.Count," 张壁纸"," wallpaper");
                if (repeated > 0 && mode != 1) message += L.T("，跳过 ") + repeated + L.Count(repeated," 张重复图片"," duplicate");
                if (failed > 0) message += (L.IsEnglish ? ", " : "，") + failed + L.T(" 张无法读取或保存");
                ShowStatus(message,4);
            }
            catch (Exception ex)
            {
                if (saved.Count > 0) LoadRecords();
                ShowStatus(L.T("导入失败：") + ex.Message,5);
            }
            finally
            {
                ImportMenu.IsEnabled = CaptureDesktop.IsEnabled = true;
                isCapturing = false;
                if (SettingsNav.IsChecked == true) RefreshUsage();
            }
        }

        private void EditWallpaper(object sender,RoutedEventArgs e)
        {
            if (Busy() || selectedRecord == null) return;
            var dialog = new InfoEditor(selectedRecord) { Owner = this };
            if (dialog.ShowDialog() != true || Busy()) return;
            try
            {
                var changed = SaveInformation(repository,dialog.Result);
                var old = records.First(r => r.Id == changed.Id);
                records[records.IndexOf(old)] = changed;
                if (activeCountry != null && activeCountry != CountryCatalog.DetectCountry(changed)) activeCountry = null;
                if (!MatchesSearch(changed, SearchTextBox.Text.Trim())) SearchTextBox.Clear();
                ApplyRecords(changed);
                ShowStatus(L.T("壁纸信息已保存"));
            }
            catch (Exception error) { ShowStatus(L.T("保存失败：") + error.Message, 5); }
        }

        internal static WallpaperRecord SaveInformation(WallpaperRepository repo, WallpaperRecord info)
        {
            var rows = repo.LoadAll();
            var row = rows.Single(r => r.Id == info.Id);
            // Saving a location or credit must not copy a localized caption into the original.
            if (row.HasBilingual)
            {
                if (info.Title != row.DisplayTitle.Trim()) { row.Title = info.Title; row.CustomTitle = true; }
                if (info.Story != (row.DisplayStory ?? "").Trim()) { row.Story = info.Story; row.CustomStory = true; }
            }
            else
            {
                row.Title = info.Title;
                row.Story = info.Story;
            }
            row.Location = info.Location;
            row.Copyright = info.Copyright;
            row.SourceName = info.SourceName;
            row.CountryOverride = info.CountryOverride;
            row.CityOverride = info.CityOverride;
            row.SiteOverride = info.SiteOverride;
            row.PinX = info.PinX;
            row.PinY = info.PinY;
            row.Edited = true;
            repo.SaveAll(rows);
            return row;
        }

        private static bool BingAddress(Uri url)
        {
            return url != null && url.Scheme == Uri.UriSchemeHttps && url.IsDefaultPort &&
                (url.Host == "bing.com" || url.Host.EndsWith(".bing.com",StringComparison.OrdinalIgnoreCase));
        }

        internal static Uri FindBingImage(Uri page, string html)
        {
            // The active Spotlight background is the full-size image. Carousel cards are thumbnails.
            var background = Regex.Match(html, @"(?:bcg-img-url|bg-img-url)[^>]{0,400}?background-image:\s*url\(['""]?(?<url>/th\?id=[^)'""\s]+)", RegexOptions.IgnoreCase);
            if (!background.Success)
                background = Regex.Match(html, @"""FullScreenUrls""\s*:\s*\[\s*""(?<url>/th\?id=[^""]+)""", RegexOptions.IgnoreCase);
            if (background.Success)
                return new Uri(page, WebUtility.HtmlDecode(background.Groups["url"].Value.Replace(@"\u0026", "&")));
            foreach (Match tag in Regex.Matches(html, @"<(?:meta|link|img)\b[^>]+>", RegexOptions.IgnoreCase))
            {
                if (!Regex.IsMatch(tag.Value, @"(?:og:image|twitter:image|image_src|btsl-(?:main-)?image)\b", RegexOptions.IgnoreCase)) continue;
                var value = Regex.Match(tag.Value, @"\b(?:content|href|src)\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase);
                Uri photo;
                if (value.Success && Uri.TryCreate(page,WebUtility.HtmlDecode(value.Groups[1].Value),out photo)
                    && BingAddress(photo) && photo.AbsolutePath.StartsWith("/th",StringComparison.OrdinalIgnoreCase))
                    return photo;
            }
            var match = Regex.Match(WebUtility.HtmlDecode(html.Replace("\\/","/")),
                @"(?:https:)?//[\w.-]+\.bing\.com/th\?id=(?:OHR|OIP|OSV|OSK|ON|OHD|OIP-C)\.[^""'\\\s<>)]+",RegexOptions.IgnoreCase);
            Uri found;
            if (match.Success && Uri.TryCreate(page,match.Value,out found) && BingAddress(found)) return found;
            throw new InvalidDataException(L.T("页面没有可用的壁纸，请粘贴必应图片直链。"));
        }

        private CaptureResult DownloadBing(string link,int mode)
        {
            var page = new Uri(link);
            if (!BingAddress(page)) throw new InvalidDataException(L.T("请使用必应 HTTPS 链接"));
            var meta = new WallpaperRecord { SourceUrl = link, SourceName = L.T("必应壁纸"), Title = L.T("必应壁纸 ") + DateTime.Now.ToString("MM.dd") };
            Uri photo = page;
            if (page.AbsolutePath.IndexOf("/spotlight",StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string html;
                if (!System.Text.RegularExpressions.Regex.IsMatch(page.Query, @"(?i)[?&]q=[^&]+"))
                    link = BingSpotlightService.BuildCanonicalSpotlightUrl(link);
                page = new Uri(link);
                meta.SourceUrl = link;
                try { html = BingSpotlightService.DownloadPage(link); }
                catch (HttpRequestException) { throw new InvalidDataException(L.T("请粘贴完整的必应聚焦页面网址，或使用必应图片直链。")); }
                photo = FindBingImage(page,html);
                meta.BingPhotoId = BingStories.ImageId(photo);
                var story = BingSpotlightService.ExtractMetadata(html);
                if (!string.IsNullOrWhiteSpace(story.Title)) meta.Title = story.Title;
                meta.Story = story.Description;
                meta.Copyright = story.Copyright;
            }
            using (var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }))
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.MaxResponseContentBufferSize = 48 * 1024 * 1024;
                client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent","Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131 Safari/537.36");
                using (var response = client.GetAsync(photo).GetAwaiter().GetResult())
                {
                    response.EnsureSuccessStatusCode();
                    var type = response.Content.Headers.ContentType;
                    string ext = type == null ? "" : type.MediaType == "image/jpeg" ? ".jpg" :
                        type.MediaType == "image/png" ? ".png" : type.MediaType == "image/bmp" ? ".bmp" : "";
                    if (ext == "") throw new InvalidDataException(L.T("请使用必应壁纸的 JPG、PNG 或 BMP 图片直链。"));
                    string temp = Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N") + ext);
                    try
                    {
                        File.WriteAllBytes(temp,response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult());
                        return repository.ImportImage(temp,mode,meta);
                    }
                    finally { if (File.Exists(temp)) File.Delete(temp); }
                }
            }
        }
    }
}
