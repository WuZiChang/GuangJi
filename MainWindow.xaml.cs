using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WallpaperJournal.Models;
using WallpaperJournal.Services;

namespace WallpaperJournal
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer statusTimer;
        private readonly DispatcherTimer greetingTimer;
        private readonly WallpaperRepository repository;
        private readonly ObservableCollection<WallpaperRecord> records;
        private readonly ObservableCollection<WallpaperRecord> visibleRecords;
        private readonly ObservableCollection<CountryCount> countryOptions;
        private bool isCapturing;
        private bool isSelectionMode;
        private WallpaperRecord selectedRecord;
        private GreetingPeriod currentGreetingPeriod;
        private string activeCountry;

        public MainWindow()
        {
            InitializeComponent();
            PreviewKeyDown += GalleryKey;
            SizeChanged += delegate { HeroFrame.Height = Math.Max(146, Math.Min(236, ActualHeight * 0.4 - 130)); };
            repository = new WallpaperRepository();
            records = new ObservableCollection<WallpaperRecord>();
            visibleRecords = new ObservableCollection<WallpaperRecord>();
            countryOptions = new ObservableCollection<CountryCount>();
            RecentItemsControl.ItemsSource = visibleRecords;
            CountryItemsControl.ItemsSource = countryOptions;

            statusTimer = new DispatcherTimer();
            statusTimer.Interval = TimeSpan.FromSeconds(2.6);
            statusTimer.Tick += StatusTimer_Tick;

            currentGreetingPeriod = GreetingService.GetPeriod(DateTime.Now);
            GreetingText.Text = GreetingService.GetGreeting(DateTime.Now);
            greetingTimer = new DispatcherTimer();
            greetingTimer.Interval = TimeSpan.FromMinutes(1);
            greetingTimer.Tick += GreetingTimer_Tick;
            greetingTimer.Start();
        }

        private void SizeAbout(object sender, SizeChangedEventArgs e)
        {
            AboutHero.Height = Math.Max(166, Math.Min(235,e.NewSize.Height - 449));
        }

        private void AboutNavigation(object sender, RoutedEventArgs e)
        {
            bool open = AboutNav.IsChecked == true;
            AboutPage.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            GalleryPage.Visibility = open || MapNav.IsChecked == true || WishNav.IsChecked == true || SettingsNav.IsChecked == true
                ? Visibility.Collapsed : Visibility.Visible;
            if (!open) { AboutPhoto.ImageSource = null; return; }
            ExitSelectionMode();
            CountryPopup.IsOpen = false;
            var version = typeof(MainWindow).Assembly.GetName().Version;
            AboutPhoto.ImageSource = HeroWallpaperImage.ImageSource ?? (records.Count == 0 ? null : SmallPhoto(records[0].ImagePath, 1400))
                ?? new BitmapImage(new Uri("pack://application:,,,/Map.png")); 
            AboutShortcut.Text = prefs == null || string.IsNullOrEmpty(prefs.Shortcut) ? "未启用" : registered ? prefs.Shortcut.Replace("+"," + ") : "快捷键不可用";
            VersionText.Text = "版本  " + version.ToString(version.Revision != 0 ? 4 : version.Build != 0 ? 3 : 2);
        }

        private void CopyVersion(object sender, RoutedEventArgs e)
        {
            try { Clipboard.SetText(Title + "  " + VersionText.Text); ShowStatus("已复制应用名称和版本号"); }
            catch (System.Runtime.InteropServices.ExternalException) { ShowStatus("剪贴板正忙，请稍后再试"); }
        }

        private void AboutStorage(object sender, RoutedEventArgs e)
        {
            SettingsNav.IsChecked = true;
            SettingQuery.Text = "存储与数据";
        }

        private void OpenCountries(object sender, EventArgs e)
        {
            CountryQuery.Focus();
        }

        private void ResetCountries(object sender, EventArgs e)
        {
            CountryQuery.Clear();
            CountryScroll.ScrollToTop();
        }

        private void FilterCountries(object sender, TextChangedEventArgs e)
        {
            if (countryOptions == null) return;
            string query = CountryQuery.Text.Trim();
            CountryPlaceholder.Visibility = CountryQuery.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            CountryItemsControl.ItemsSource = query.Length == 0 ? (System.Collections.IEnumerable)countryOptions :
                countryOptions.Where(c => c.Name.IndexOf(query,StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
            CountryNone.Visibility = CountryItemsControl.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            CountryScroll.ScrollToTop();
        }

        private void CountryKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) CountryPopup.IsOpen = false;
            else if (e.Key == Key.Enter && CountryQuery.Text.Trim().Length > 0 && CountryItemsControl.Items.Count > 0)
                SetCountryFilter(((CountryCount)CountryItemsControl.Items[0]).Name);
            else return;
            e.Handled = true;
        }

        private void DismissStatus(object sender, RoutedEventArgs e) { StatusTimer_Tick(null, EventArgs.Empty); }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Rect workArea = SystemParameters.WorkArea;
            Width = Math.Min(Width, workArea.Width);
            Height = Math.Min(Height, workArea.Height);
            Left = workArea.Left + ((workArea.Width - Width) / 2);
            Top = workArea.Top + ((workArea.Height - Height) / 2);

            InitializeSettings();
            LoadRecords();
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left)
            {
                return;
            }

            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }

            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            MaximizeButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private async void RecordButton_Click(object sender, RoutedEventArgs e)
        {
            if (Busy())
            {
                return;
            }

            Button button = sender as Button;
            string previousContent = button == null ? string.Empty : Convert.ToString(button.Content);

            isCapturing = true;
            if (button != null)
            {
                button.IsEnabled = false;
                button.Content = "正在记录...";
            }

            ShowStatus("正在读取当前桌面壁纸…");

            try
            {
                int mode = prefs.Duplicate;
                bool enrich = prefs.Enrich;
                CaptureResult result = await Task.Run(
                    () => repository.CaptureCurrentWallpaper(enrich, mode));

                if (result.WasCreated)
                {
                    records.Insert(0, result.Record);
                    ApplyRecords(result.Record);
                    ShowStatus(string.IsNullOrWhiteSpace(result.Record.Story)
                        ? "图片已保存，可在详情中编辑地点和故事"
                        : "已保存并补全必应图片故事", 3.6);
                }
                else
                {
                    if (mode == 1) return;
                    var existing = records.FirstOrDefault(r => r.Id == result.Record.Id);
                    if (existing != null) records[records.IndexOf(existing)] = result.Record;
                    ApplyRecords(result.Record);
                    ShowStatus("这张壁纸已经记录过了");
                }
            }
            catch (FileNotFoundException)
            {
                ShowStatus("没有找到当前壁纸文件，请等待壁纸切换完成后再试", 4.2);
            }
            catch (Exception)
            {
                ShowStatus("记录失败，请稍后再试", 4.2);
            }
            finally
            {
                isCapturing = false;
                if (SettingsNav.IsChecked == true) RefreshUsage();
                if (button != null)
                {
                    button.IsEnabled = true;
                    button.Content = previousContent;
                }
            }
        }

        private void RecordCard_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            WallpaperRecord record = button == null ? null : button.Tag as WallpaperRecord;
            if (record != null)
            {
                if (isSelectionMode)
                {
                    record.IsSelected = !record.IsSelected;
                    UpdateSelectionSummary();
                }
                else
                {
                    SelectRecord(record);
                }
            }
        }

        private void LoadRecords()
        {
            try
            {
                IList<WallpaperRecord> storedRecords = repository.LoadAll();
                records.Clear();
                foreach (WallpaperRecord record in storedRecords
                    .OrderByDescending(item => item.CapturedAt))
                {
                    records.Add(record);
                }

                ApplyRecords(records.FirstOrDefault());
            }
            catch
            {
                ApplyRecords(null);
                ShowStatus("读不到历史记录，你可以继续记录新壁纸", 4.2);
            }
        }

        private void ApplyRecords(WallpaperRecord selectedRecord)
        {
            WallpaperCountText.Text = records.Count.ToString();
            

            DateTime earliest = records.Select(item => item.CapturedAt)
                .Where(date => date != DateTime.MinValue).DefaultIfEmpty().Min();
            JournalSince.Text = records.Count == 0 ? "等你记录第一张风景"
                : earliest == DateTime.MinValue ? "尚无记录日期"
                : "从 " + earliest.ToString("yyyy.MM.dd") + " 开始记录";

            RefreshCountryOptions();
            RefreshTravel();
            RefreshVisibleRecords(selectedRecord);
            if (MapNav.IsChecked == true) PopulateMap();
        }

        private void RefreshCountryOptions()
        {
            IList<CountryCount> countries = CountryCatalog.CountCountries(records);
            LocationCountText.Text = countries.Count(c => c.Name != CountryCatalog.Unknown).ToString();
            countryOptions.Clear();
            foreach (CountryCount country in countries)
            {
                countryOptions.Add(country);
            }

            if (!string.IsNullOrWhiteSpace(activeCountry) &&
                !countryOptions.Any(item =>
                    string.Equals(item.Name, activeCountry, StringComparison.Ordinal)))
            {
                activeCountry = null;
            }

            if (string.IsNullOrWhiteSpace(activeCountry))
            {
                CountryFilterButton.Content = "全部国家 ▾";
            }
            else
            {
                CountryCount selectedCountry = countryOptions.First(item =>
                    string.Equals(item.Name, activeCountry, StringComparison.Ordinal));
                CountryFilterButton.Content = selectedCountry.DisplayText + " ▾";
            }

            UpdateFilterVisuals();
        }

        private void RefreshVisibleRecords(WallpaperRecord preferredRecord)
        {
            string query = SearchTextBox.Text.Trim();
            visibleRecords.Clear();
            foreach (WallpaperRecord record in records)
            {
                if (query.Length > 0 && !MatchesSearch(record, query)) continue;
                if (string.IsNullOrWhiteSpace(activeCountry) ||
                    string.Equals(
                        CountryCatalog.DetectCountry(record),
                        activeCountry,
                        StringComparison.Ordinal))
                {
                    visibleRecords.Add(record);
                }
            }

            RecentSummary.Text = visibleRecords.Count + " 张壁纸  ·  " + visibleRecords.Count(item => !string.IsNullOrWhiteSpace(item.Story)) + " 篇故事";
            bool hasVisibleRecords = visibleRecords.Count > 0;
            HeroFrame.Visibility = !hasVisibleRecords && query.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            DetailsToggle.Visibility = BatchSelectButton.Visibility = hasVisibleRecords ? Visibility.Visible : Visibility.Collapsed;
            LayoutDetails();
            RecentEmptyState.Visibility =
                hasVisibleRecords ? Visibility.Collapsed : Visibility.Visible;
            RecentItemsScroll.Visibility =
                hasVisibleRecords ? Visibility.Visible : Visibility.Collapsed;

            if (!hasVisibleRecords)
            {
                EmptyHeading.Text = query.Length == 0 ? "你的壁纸日记还是空白" : "没有匹配的壁纸";
                EmptyCaption.Text = query.Length == 0 ? "点击右上角按钮，记录喜欢的风景。" : "换个关键词，或按 Esc 清空搜索。";
                ResetHero();
                ShowDetails(null);
                return;
            }

            WallpaperRecord displayRecord = preferredRecord;
            if (displayRecord == null || !visibleRecords.Contains(displayRecord))
            {
                displayRecord = visibleRecords[0];
            }

            ApplyHero(displayRecord);
            ShowDetails(displayRecord);
        }

        private void CountryFilterButton_Click(object sender, RoutedEventArgs e)
        {
            if (isSelectionMode)
            {
                return;
            }

            CountryPopup.IsOpen = !CountryPopup.IsOpen;
        }

        private void AllRecordsButton_Click(object sender, RoutedEventArgs e)
        {
            SetCountryFilter(null);
        }

        private void AllCountriesButton_Click(object sender, RoutedEventArgs e)
        {
            SetCountryFilter(null);
        }

        private void CountryItem_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            CountryCount country = button == null ? null : button.Tag as CountryCount;
            if (country != null)
            {
                SetCountryFilter(country.Name);
            }
        }

        private void SetCountryFilter(string country)
        {
            CountryPopup.IsOpen = false;
            activeCountry = country;
            ExitSelectionMode();
            ApplyRecords(null);
            ShowStatus(
                string.IsNullOrWhiteSpace(country)
                    ? "已显示全部国家"
                    : "已显示 " + country + " 的壁纸",
                2.2);
        }

        private void BatchSelectButton_Click(object sender, RoutedEventArgs e)
        {
            CountryPopup.IsOpen = false;
            if (isSelectionMode)
            {
                ExitSelectionMode();
                return;
            }

            AllRecordsButton.Visibility = CountryFilterButton.Visibility = Visibility.Collapsed;
            isSelectionMode = true;
            RecentItemsControl.Tag = true;
            BatchSelectButton.Content = "取消选择";
            DeleteSelectedButton.Visibility = Visibility.Visible;
            CountryFilterButton.IsEnabled = false;
            AllRecordsButton.IsEnabled = false;
            UpdateFilterVisuals();
            UpdateSelectionSummary();
        }

        private void UpdateSelectionSummary()
        {
            int selectedCount = records.Count(item => item.IsSelected);
            DeleteSelectedButton.Content = selectedCount > 0
                ? string.Format("删除（{0}）", selectedCount)
                : "删除";
        }

        private async void DeleteSelectedButton_Click(object sender, RoutedEventArgs e)
        {
            if (Busy()) return;
            List<WallpaperRecord> selected = records
                .Where(item => item.IsSelected)
                .ToList();

            if (selected.Count == 0)
            {
                ShowStatus("请先选择要删除的壁纸");
                return;
            }

            if (!JournalPrompt.Ask(this, "删除 " + selected.Count + " 张壁纸？",
                "所选壁纸、关联心愿、打卡日记和实拍照片副本都会移除。原始实拍文件不受影响。",
                "删除壁纸", true)) return;

            if (Busy()) return;
            isCapturing = true;
            DeleteSelectedButton.IsEnabled = false;
            try
            {
                int deletedCount = await Task.Run(
                    () => repository.DeleteRecords(selected.Select(item => item.Id)));

                for (int index = records.Count - 1; index >= 0; index--)
                {
                    if (records[index].IsSelected)
                    {
                        records.RemoveAt(index);
                    }
                }

                selectedRecord = null;
                activeCountry = null;
                ExitSelectionMode();
                ApplyRecords(records.FirstOrDefault());
                ShowStatus(string.Format("已删除 {0} 张壁纸", deletedCount), 3.2);
            }
            catch
            {
                ShowStatus("删除失败，请稍后再试", 4.2);
            }
            finally
            {
                isCapturing = false;
                DeleteSelectedButton.IsEnabled = true;
            }
        }

        private void ExitSelectionMode()
        {
            for (int index = 0; index < records.Count; index++)
            {
                records[index].IsSelected = false;
            }

            AllRecordsButton.Visibility = CountryFilterButton.Visibility = Visibility.Visible;
            isSelectionMode = false;
            RecentItemsControl.Tag = false;
            BatchSelectButton.Content = "批量选择";
            DeleteSelectedButton.Visibility = Visibility.Collapsed;
            DeleteSelectedButton.Content = "删除";
            CountryFilterButton.IsEnabled = true;
            AllRecordsButton.IsEnabled = true;
            UpdateFilterVisuals();
        }

        private void UpdateFilterVisuals()
        {
            SolidColorBrush selectedBrush =
                new SolidColorBrush(Color.FromRgb(253, 232, 199));

            if (isSelectionMode)
            {
                AllRecordsButton.Background = Brushes.Transparent;
                CountryFilterButton.Background = Brushes.Transparent;
                BatchSelectButton.Background = selectedBrush;
            }
            else
            {
                AllRecordsButton.Background = string.IsNullOrWhiteSpace(activeCountry)
                    ? selectedBrush
                    : Brushes.Transparent;
                CountryFilterButton.Background = string.IsNullOrWhiteSpace(activeCountry)
                    ? Brushes.Transparent
                    : selectedBrush;
                BatchSelectButton.Background = Brushes.Transparent;
            }
        }

        private void ApplyHero(WallpaperRecord record)
        {
            HeroWallpaperImage.ImageSource = LoadImage(record.ImagePath);
            HeroPhoto.Visibility = Visibility.Visible;
            HeroImageShade.Visibility = Visibility.Visible;
            HeroDecor.Visibility = Visibility.Collapsed;
            HeroEyebrowText.Text = LocationLabel(record);
            PreviewAction.Visibility = Visibility.Visible;
            HeroPager.Visibility = visibleRecords.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
            HeroIndex.Text = string.Format("{0:00}  /  {1:00}", visibleRecords.IndexOf(record)+1, visibleRecords.Count);
            HeroTitleText.Text = record.DisplayTitle;
            HeroSubtitleText.Text = string.Format(
                "记录于 {0}  ·  {1} ",
                record.CapturedAt.ToString("M月d日 HH:mm"),
                record.ResolutionText);
        }

        private void ResetHero()
        {
            HeroPager.Visibility = PreviewAction.Visibility = Visibility.Collapsed;
            HeroWallpaperImage.ImageSource = null;
            HeroPhoto.Visibility = Visibility.Collapsed;
            HeroImageShade.Visibility = Visibility.Collapsed;
            HeroDecor.Visibility = Visibility.Visible;
            HeroEyebrowText.Text = "今天的桌面";
            HeroTitleText.Text = "收藏第一张风景";
            HeroSubtitleText.Text = "遇到喜欢的壁纸时，点一次按钮。我们会把图片、标题和故事一起收好。";
        }

        private void SelectRecord(WallpaperRecord record)
        {
            if (record == null)
            {
                return;
            }

            ApplyHero(record);
            ShowDetails(record);
        }

        private void ShowDetails(WallpaperRecord record)
        {
            if (selectedRecord != null) selectedRecord.IsCurrent = false;
            DetailsActions.Visibility = record == null ? Visibility.Collapsed : Visibility.Visible;
            FileInfoPanel.IsExpanded = false;
            if (record == null)
            {
                selectedRecord = null;
                DetailsEmptyState.Visibility = Visibility.Visible;
                DetailsContentScroll.Visibility = Visibility.Collapsed;
                return;
            }

            BindTripActions(record, WishAction, CheckAction);
            record.IsCurrent = true;
            selectedRecord = record;
            DetailsEmptyState.Visibility = Visibility.Collapsed;
            DetailsContentScroll.Visibility = Visibility.Visible;
            DetailsContentScroll.ScrollToTop();

            
            DetailsTitleText.Text = record.DisplayTitle;
            var location = CountryCatalog.Resolve(record);
            DetailsLocationText.Text = LocationLabel(record);
            DetailsLocationText.Visibility = location.Place == null && record.CountryOverride == null ? Visibility.Collapsed : Visibility.Visible;
            LocateButton.Visibility = location.Place == null ? Visibility.Collapsed : Visibility.Visible;
            DetailsDateText.Text = record.CapturedAt.ToString("yyyy年M月d日 HH:mm");
            DetailsResolutionText.Text = record.ResolutionText;

            DetailsStoryText.Text = string.IsNullOrWhiteSpace(record.Story)
                ? "点击右上角的铅笔，添加地点和图片故事。"
                : record.Story;

            DetailsFileInfoText.Text = string.Format(
                "文件大小  {0}\n本地文件  {1}",
                record.FileSizeText,
                record.LocalFileName);
            DetailsHashText.Text = "SHA-256  " + record.ShortHash + "…";

            DetailsSource.Text = "图片来源  " + (string.IsNullOrWhiteSpace(record.SourceName)
                ? (string.IsNullOrWhiteSpace(record.SourceUrl) ? "桌面壁纸" : "必应壁纸") : record.SourceName);
            DetailsCopyrightText.Text = record.Copyright ?? string.Empty;
            DetailsCopyrightText.Visibility = string.IsNullOrWhiteSpace(record.Copyright)
                ? Visibility.Collapsed
                : Visibility.Visible;
            BingLinkButton.Header = string.IsNullOrWhiteSpace(record.Story)
                ? "粘贴必应链接补全"
                : "更换必应来源";
            OpenSourceButton.Visibility = string.IsNullOrWhiteSpace(record.SourceUrl)
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private async void BingLinkButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedRecord == null)
            {
                return;
            }

            if (Busy()) return;
            BingLinkDialog dialog = new BingLinkDialog();
            dialog.Owner = this;
            bool? result = dialog.ShowDialog();
            if (result != true)
            {
                return;
            }

            if (Busy()) return;
            isCapturing = true;
            var targetRecord = selectedRecord;
            string originalContent = Convert.ToString(BingLinkButton.Header);
            BingLinkButton.IsEnabled = false;
            BingLinkButton.Header = "正在提取...";
            ShowStatus("正在读取必应图片介绍…", 4);

            try
            {
                bool updated = await Task.Run(
                    () => repository.EnrichRecordFromUrl(targetRecord, dialog.Link));

                if (updated)
                {
                    ApplyRecords(selectedRecord);
                    ShowStatus("必应标题和图片介绍已补全", 3.4);
                }
                else
                {
                    ShowStatus("无法从该链接读取介绍，请稍后再试", 4.2);
                }
            }
            catch
            {
                ShowStatus("读取必应介绍时出错，请稍后再试", 4.2);
            }
            finally
            {
                isCapturing = false;
                BingLinkButton.IsEnabled = true;
                BingLinkButton.Header = originalContent;
            }
        }

        private void OpenSourceButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedRecord == null ||
                string.IsNullOrWhiteSpace(selectedRecord.SourceUrl))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = selectedRecord.SourceUrl,
                    UseShellExecute = true
                });
            }
            catch
            {
                ShowStatus("无法打开必应页面", 3.2);
            }
        }

        private static BitmapImage LoadImage(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return null;
            }

            try
            {
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(path, UriKind.Absolute);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch
            {
                return null;
            }
        }

        private void SearchTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateSearchPlaceholder();
            if (records != null) { ExitSelectionMode(); RefreshVisibleRecords(selectedRecord); }
        }

        private void SearchTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            UpdateSearchPlaceholder();
        }

        private void SearchTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            UpdateSearchPlaceholder();
        }

        private void UpdateSearchPlaceholder()
        {
            ClearQuery.Visibility = SearchTextBox.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            SearchFrame.BorderBrush = SearchTextBox.IsKeyboardFocusWithin ? Brushes.Orange : Brushes.Transparent;
            SearchPlaceholder.Visibility =
                SearchTextBox.Text.Length == 0 && !SearchTextBox.IsKeyboardFocusWithin
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void ShowStatus(string message)
        {
            ShowStatus(message, 2.6);
        }

        private void ShowStatus(string message, double seconds)
        {
            if (!IsVisible && tray != null && !message.StartsWith("正在"))
                tray.ShowBalloonTip(2500, "光迹", message, System.Windows.Forms.ToolTipIcon.Info);
            StatusText.Text = message;
            StatusToast.Visibility = Visibility.Visible;
            FadeIn(StatusToast);
            statusTimer.Stop();
            statusTimer.Interval = TimeSpan.FromSeconds(seconds);
            statusTimer.Start();
        }

        private void StatusTimer_Tick(object sender, EventArgs e)
        {
            statusTimer.Stop();
            StatusToast.Visibility = Visibility.Collapsed;
        }

        private void GreetingTimer_Tick(object sender, EventArgs e)
        {
            GreetingPeriod period = GreetingService.GetPeriod(DateTime.Now);
            if (period != currentGreetingPeriod)
            {
                currentGreetingPeriod = period;
                GreetingText.Text = GreetingService.GetGreeting(DateTime.Now);
            }
        }
    }
}




