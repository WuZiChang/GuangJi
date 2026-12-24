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
using System.Windows.Interop;
using System.Runtime.InteropServices;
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
            string language = null;
            try { language = JournalSettings.Load().Language; }
            catch { /* InitializeSettings reports invalid preferences. */ }
            L.Set(language);
            InitializeComponent();
            PreviewKeyDown += GalleryKey;
            Closed += delegate { syncClosed = true; StopStorySync(); };
            SourceInitialized += delegate {
                HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(FitMaximized);
            };
            Rect area = SystemParameters.WorkArea;
            MinWidth = Math.Min(MinWidth, area.Width);
            MinHeight = Math.Min(MinHeight, area.Height);
            Width = Math.Min(Width, Math.Max(MinWidth, area.Width - 64));
            Height = Math.Min(Height, Math.Max(MinHeight, area.Height - 48));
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
                ?? (ImageSource)FindResource("UiMap");
            AboutShortcut.Text = prefs == null || string.IsNullOrEmpty(prefs.Shortcut) ? L.T("未启用") : registered ? prefs.Shortcut.Replace("+"," + ") : L.T("快捷键不可用");
            VersionText.Text = "v" + version.ToString(3);
        }

        private void AboutStorage(object sender, RoutedEventArgs e)
        {
            SettingsNav.IsChecked = true;
            SettingQuery.Text = L.T("存储与数据");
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
                countryOptions.Where(c => c.DisplayText.IndexOf(query,StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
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

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowLimits
        {
            public System.Drawing.Point Reserved, MaxSize, MaxPosition, MinTrack, MaxTrack;
        }

        // A borderless WindowChrome otherwise extends past the monitor and under the taskbar.
        private IntPtr FitMaximized(IntPtr hwnd, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            const int WM_GETMINMAXINFO = 0x24;
            if (message != WM_GETMINMAXINFO || l == IntPtr.Zero) return IntPtr.Zero;
            var screen = System.Windows.Forms.Screen.FromHandle(hwnd);
            var work = screen.WorkingArea;
            var limits = (WindowLimits)Marshal.PtrToStructure(l, typeof(WindowLimits));
            limits.MaxPosition = new System.Drawing.Point(work.Left - screen.Bounds.Left, work.Top - screen.Bounds.Top);
            limits.MaxSize = new System.Drawing.Point(work.Width, work.Height);
            var source = HwndSource.FromHwnd(hwnd);
            if (source == null || source.CompositionTarget == null) return IntPtr.Zero;
            var dpi = source.CompositionTarget.TransformToDevice;
            limits.MinTrack = new System.Drawing.Point(Math.Min(work.Width, (int)Math.Ceiling(MinWidth * dpi.M11)),
                Math.Min(work.Height, (int)Math.Ceiling(MinHeight * dpi.M22)));
            Marshal.StructureToPtr(limits, l, false);
            handled = true;
            return IntPtr.Zero;
        }

        private void FitWorkspace(object sender, SizeChangedEventArgs e)
        {
            if (Workspace == null || e.NewSize.IsEmpty) return;
            double factor = Math.Min(1, Math.Min(e.NewSize.Width / 1120, e.NewSize.Height / 700));
            if (factor <= 0) return;
            Workspace.LayoutTransform = factor == 1 ? Transform.Identity : new ScaleTransform(factor, factor);
            HeroFrame.Height = Math.Max(146, Math.Min(236, e.NewSize.Height / factor * .4 - 130));
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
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
            MaximizeButton.SetResourceReference(ToolTipProperty, WindowState == WindowState.Maximized ? "UiRestoreSize" : "UiMaximize");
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


            isCapturing = true;
            if (button != null)
            {
                button.IsEnabled = false;
                button.Content = L.T("正在记录...");
            }

            ShowStatus(L.T("正在读取当前桌面壁纸…"));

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
                        ? L.T("图片已保存，可在详情中编辑地点和故事")
                        : L.T("已保存并补全必应图片故事"), 3.6);
                }
                else
                {
                    if (mode == 1) return;
                    var existing = records.FirstOrDefault(r => r.Id == result.Record.Id);
                    if (existing != null) records[records.IndexOf(existing)] = result.Record;
                    ApplyRecords(result.Record);
                    ShowStatus(L.T("这张壁纸已经记录过了"));
                }
            }
            catch (FileNotFoundException)
            {
                ShowStatus(L.T("没有找到当前壁纸文件，请等待壁纸切换完成后再试"), 4.2);
            }
            catch (Exception)
            {
                ShowStatus(L.T("记录失败，请稍后再试"), 4.2);
            }
            finally
            {
                isCapturing = false;
                if (SettingsNav.IsChecked == true) RefreshUsage();
                if (button != null)
                {
                    button.IsEnabled = true;
                    button.SetResourceReference(Button.ContentProperty, "UiCaptureDesktop");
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
                ShowStatus(L.T("读不到历史记录，你可以继续记录新壁纸"), 4.2);
            }
        }

        private void ApplyRecords(WallpaperRecord selectedRecord)
        {
            WallpaperCountText.Text = records.Count.ToString();


            DateTime earliest = records.Select(item => item.CapturedAt)
                .Where(date => date != DateTime.MinValue).DefaultIfEmpty().Min();
            JournalSince.Text = records.Count == 0 ? L.T("等你记录第一张风景")
                : earliest == DateTime.MinValue ? L.T("尚无记录日期")
                : L.T("从 ") + earliest.ToString("yyyy.MM.dd") + L.T(" 开始记录");

            RefreshCountryOptions();
            RefreshTravel();
            RefreshVisibleRecords(selectedRecord);
            if (MapNav.IsChecked == true) PopulateMap();
            QueueStorySync();
        }

        private void RefreshCountryOptions()
        {
            IList<CountryCount> countries = CountryCatalog.CountCountries(records);
            LocationCountText.Text = countries.Count(c => c.Name != CountryCatalog.Unknown).ToString();
            CountryUnit.Text = L.IsEnglish && LocationCountText.Text == "1" ? "country" : L.T("个国家");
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
                CountryFilterButton.Content = L.T("全部国家 ▾");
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

            int stories = visibleRecords.Count(item => !string.IsNullOrWhiteSpace(item.DisplayStory));
            RecentSummary.Text = visibleRecords.Count + L.T(" 张壁纸  ·  ") + stories + L.Count(stories, " 篇故事", " story");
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
                EmptyHeading.Text = query.Length == 0 ? L.T("你的壁纸日记还是空白") : L.T("没有匹配的壁纸");
                EmptyCaption.Text = query.Length == 0 ? L.T("点击右上角按钮，记录喜欢的风景。") : L.T("换个关键词，或按 Esc 清空搜索。");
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
                    ? L.T("已显示全部国家")
                    : L.T("已显示 ") + L.T(country) + L.T(" 的壁纸"),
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
            BatchSelectButton.Content = L.T("取消选择");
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
                ? string.Format(L.T("删除（{0}）"), selectedCount)
                : L.T("删除");
        }

        private async void DeleteSelectedButton_Click(object sender, RoutedEventArgs e)
        {
            if (Busy()) return;
            List<WallpaperRecord> selected = records
                .Where(item => item.IsSelected)
                .ToList();

            if (selected.Count == 0)
            {
                ShowStatus(L.T("请先选择要删除的壁纸"));
                return;
            }

            if (!JournalPrompt.Ask(this, L.T("删除 ") + selected.Count + L.Count(selected.Count," 张壁纸？"," wallpaper?"),
                L.T("所选壁纸、关联心愿、打卡日记和实拍照片副本都会移除。原始实拍文件不受影响。"),
                L.T("删除壁纸"), true)) return;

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
                ShowStatus(string.Format(L.Count(deletedCount,"已删除 {0} 张壁纸","Deleted {0} wallpaper"), deletedCount), 3.2);
            }
            catch
            {
                ShowStatus(L.T("删除失败，请稍后再试"), 4.2);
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
            BatchSelectButton.Content = L.T("批量选择");
            DeleteSelectedButton.Visibility = Visibility.Collapsed;
            DeleteSelectedButton.Content = L.T("删除");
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
                L.T("记录于 {0}  ·  {1} "),
                record.CapturedAt.ToString(L.T("M月d日 HH:mm")),
                record.ResolutionText);
        }

        private void ResetHero()
        {
            HeroPager.Visibility = PreviewAction.Visibility = Visibility.Collapsed;
            HeroWallpaperImage.ImageSource = null;
            HeroPhoto.Visibility = Visibility.Collapsed;
            HeroImageShade.Visibility = Visibility.Collapsed;
            HeroDecor.Visibility = Visibility.Visible;
            HeroEyebrowText.Text = L.T("今天的桌面");
            HeroTitleText.Text = L.T("收藏第一张风景");
            HeroSubtitleText.Text = L.T("遇到喜欢的壁纸时，点一次按钮。我们会把图片、标题和故事一起收好。");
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
            DetailsDateText.Text = record.CapturedAt.ToString(L.T("yyyy年M月d日 HH:mm"));
            DetailsResolutionText.Text = record.ResolutionText;

            DetailsStoryText.Text = string.IsNullOrWhiteSpace(record.DisplayStory)
                ? L.T("点击右上角的铅笔，添加地点和图片故事。")
                : record.DisplayStory;

            DetailsFileInfoText.Text = string.Format(
                L.T("文件大小  {0}\n本地文件  {1}"),
                record.FileSizeText,
                record.LocalFileName);
            DetailsHashText.Text = "SHA-256  " + record.ShortHash + "…";

            DetailsSource.Text = L.T("图片来源  ") + (string.IsNullOrWhiteSpace(record.SourceName)
                ? (string.IsNullOrWhiteSpace(record.SourceUrl) ? L.T("桌面壁纸") : L.T("必应壁纸")) : L.Source(record.SourceName));
            DetailsCopyrightText.Text = record.Copyright ?? string.Empty;
            DetailsCopyrightText.Visibility = string.IsNullOrWhiteSpace(record.Copyright)
                ? Visibility.Collapsed
                : Visibility.Visible;
            BingLinkButton.Header = string.IsNullOrWhiteSpace(record.Story)
                ? L.T("粘贴必应链接补全")
                : L.T("更换必应来源");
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

            BingLinkButton.IsEnabled = false;
            BingLinkButton.Header = L.T("正在提取...");
            ShowStatus(L.T("正在读取必应图片介绍…"), 4);

            try
            {
                bool updated = await Task.Run(
                    () => repository.EnrichRecordFromUrl(targetRecord, dialog.Link));

                if (updated)
                {
                    ApplyRecords(selectedRecord);
                    ShowStatus(L.T("必应标题和图片介绍已补全"), 3.4);
                }
                else
                {
                    ShowStatus(L.T("无法从该链接读取介绍，请稍后再试"), 4.2);
                }
            }
            catch
            {
                ShowStatus(L.T("读取必应介绍时出错，请稍后再试"), 4.2);
            }
            finally
            {
                isCapturing = false;
                BingLinkButton.IsEnabled = true;
                BingLinkButton.Header = selectedRecord == null || string.IsNullOrWhiteSpace(selectedRecord.Story)
                    ? L.T("粘贴必应链接补全") : L.T("更换必应来源");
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
                ShowStatus(L.T("无法打开必应页面"), 3.2);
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
            if (!IsVisible && tray != null && !message.EndsWith("…") && !message.StartsWith("正在"))
                tray.ShowBalloonTip(2500, L.T("光迹"), message, System.Windows.Forms.ToolTipIcon.Info);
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




