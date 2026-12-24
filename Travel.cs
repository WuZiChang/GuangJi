using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using Microsoft.Win32;
using WallpaperJournal.Models;
using WallpaperJournal.Services;

namespace WallpaperJournal
{
    public partial class VisitEditor : Window
    {
        internal readonly List<string> Files = new List<string>();
        internal Visit Result;

        public VisitEditor(WallpaperRecord record, string place)
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            Cover.ImageSource = MainWindow.SmallPhoto(record.ImagePath, 1280);
            var old = record.Trip;
            Subject.Text = record.DisplayTitle;
            DayInput.DisplayDateEnd = DateTime.Today;
            DayInput.SelectedDate = DateTime.Today;
            PlaceInput.Text = place;
            if (old != null)
            {
                Heading.Text = L.T("编辑旅行打卡");
                SaveVisit.Content = L.T("保存修改");
                DateTime day;
                if (DateTime.TryParse(old.Date, out day) && day <= DateTime.Today) DayInput.SelectedDate = day;
                PlaceInput.Text = old.Place;
                CompanyInput.Text = old.Company;
                StoryInput.Text = old.Story;
                Files.AddRange(record.VisitPhotos.Select(JournalArchive.PhotoPath));
            }
            ShowFiles();
        }

        private void VisitKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.S || Keyboard.Modifiers != ModifierKeys.Control) return;
            e.Handled = true;
            SaveVisit.Focus();
            Accept(sender,e);
        }

        private void VisitChanged(object sender, RoutedEventArgs e)
        {
            if (VisitError != null) VisitError.Visibility = Visibility.Collapsed;
        }

        private void PhotoLeave(object sender, DragEventArgs e)
        {
            PickButton.Background = new SolidColorBrush(Color.FromRgb(250,235,215));
        }

        private void DragCover(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void PhotoDrag(object sender, DragEventArgs e)
        {
            PickButton.Background = Brushes.Bisque;
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void PhotoDrop(object sender, DragEventArgs e)
        {
            PhotoLeave(sender,e);
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null) AddPhotos(paths);
            e.Handled = true;
        }

        private void PickPhotos(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Multiselect = true, Filter = L.T("照片|*.jpg;*.jpeg;*.png;*.bmp") };
            if (dialog.ShowDialog(this) != true) return;
            AddPhotos(dialog.FileNames);
        }

        private void AddPhotos(string[] paths)
        {
            int skipped = 0;
            foreach (var file in paths)
            {
                if (Files.Contains(file, StringComparer.OrdinalIgnoreCase)) continue;
                if (!new[] { ".jpg", ".jpeg", ".png", ".bmp" }.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)
                    || MainWindow.SmallPhoto(file) == null)
                {
                    skipped++;
                    continue;
                }
                Files.Add(file);
            }
            ShowFiles();
            if (skipped > 0) JournalPrompt.Inform(this, L.T("有 ") + skipped + L.T(" 张照片未能添加"), L.T("请检查文件是否可读。支持 JPG、PNG 和 BMP 照片。"));
        }

        private void ShowFiles()
        {
            Album.Children.Clear();
            if (!IsLoaded) Height = Files.Count == 0 ? 616 : 680;
            else if (Files.Count > 0 && Height < 680 && WindowState == WindowState.Normal)
            {
                Height = Math.Min(680, MaxHeight);
                Top = Math.Max(SystemParameters.WorkArea.Top, Math.Min(Top, SystemParameters.WorkArea.Bottom - Height));
            }
            PhotoCount.Text = Files.Count == 0 ? L.T("可稍后补充照片") : L.T("已选 ") + Files.Count + L.Count(Files.Count," 张照片"," photo");
            PickButton.Height = Files.Count == 0 ? 72 : 56;
            foreach (var file in Files)
            {
                var photo = MainWindow.SmallPhoto(file);
                var tile = new Grid { Width = 100, Height = 68, Margin = new Thickness(0,10,9,0) };
                var frame = new Border { CornerRadius = new CornerRadius(9), Background = Brushes.Bisque };
                if (photo != null) frame.Background = new ImageBrush(photo) { Stretch = Stretch.UniformToFill };
                else frame.Child = new TextBlock {Text=L.T("照片缺失"), VerticalAlignment=VerticalAlignment.Center};
                tile.Children.Add(frame);
                var button = new Button { Content = "\uE711", FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    FontSize = 10, Width = 22, Height = 22, Margin = new Thickness(4), ToolTip = L.T("移除这张照片"),
                    Style = (Style)FindResource("Action"), HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top, Background = new SolidColorBrush(Color.FromArgb(170,30,20,12)),
                    Foreground = Brushes.White };
                button.Click += delegate { Files.Remove(file); ShowFiles(); };
                tile.Children.Add(button);
                Album.Children.Add(tile);
            }
        }

        private void Accept(object sender, RoutedEventArgs e)
        {
            DateTime date;
            if (!DateTime.TryParse(DayInput.Text, DayInput.Language.GetSpecificCulture(), DateTimeStyles.None, out date) || date.Date > DateTime.Today ||
                string.IsNullOrWhiteSpace(PlaceInput.Text))
            {
                bool missing = string.IsNullOrWhiteSpace(PlaceInput.Text);
                VisitError.Text = missing ? L.T("请填写实际打卡地点") : L.T("请选择今天或之前的日期");
                VisitError.Visibility = Visibility.Visible;
                if (missing) PlaceInput.Focus(); else DayInput.Focus();
                return;
            }
            Result = new Visit { Date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Place = PlaceInput.Text.Trim(), Company = CompanyInput.Text.Trim(), Story = StoryInput.Text.Trim() };
            DialogResult = true;
        }
    }

    public partial class MainWindow
    {
        private WallpaperRecord travelItem;

        internal static BitmapImage SmallPhoto(string path, int width = 220)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.DecodePixelWidth = width;
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            }
            catch { return null; }
        }

        private static string VisitImage(WallpaperRecord item)
        {
            return item.VisitPhotos.Length == 0 ? item.ImagePath : JournalArchive.PhotoPath(item.VisitPhotos[0]);
        }

        private static void BindTripActions(WallpaperRecord item, Button wish, Button check)
        {
            wish.Tag = check.Tag = item;
            wish.Visibility = item.Trip == null ? Visibility.Visible : Visibility.Collapsed;
            wish.Content = item.Wanted ? L.T("取消想去") : L.T("＋ 想去");
            check.Content = item.Trip == null ? L.T("我来过这里") : L.T("查看打卡");
        }

        private void TravelNavigation(object sender, RoutedEventArgs e)
        {
            bool open = WishNav.IsChecked == true;
            WishPage.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            GalleryPage.Visibility = open || MapNav.IsChecked == true || SettingsNav.IsChecked == true
                ? Visibility.Collapsed : Visibility.Visible;
            if (open)
            {
                ExitSelectionMode();
                CountryPopup.IsOpen = false;
                RefreshTravel();
            }
            else
            {
                ThenPhoto.Source = NowPhoto.Source = null;
                TripAlbum.Children.Clear();
                WishList.Children.Clear(); wishPhotos.Clear();
            }
        }

        private void FitWish(object sender, SizeChangedEventArgs e)
        {
            SizeTripPhotos();
        }
        private void SizeTripPhotos()
        {
            bool pair = travelItem != null && travelItem.VisitPhotos.Length > 0;
            double height = Math.Max(128, Math.Min(270, WishPage.ActualHeight * .42 - 126));
            WishCover.Height = pair ? height : Math.Min(286,height + 62);
            VisitCover.Height = height;
        }

        private int wishMode;
        private readonly List<Border> wishPhotos = new List<Border>();

        private void WishScrolled(object sender, ScrollChangedEventArgs e)
        {
            LoadWishPhotos();
        }

        private void LoadWishPhotos()
        {
            // Each list row occupies 76 px plus 6 px spacing.
            int first = Math.Max(0, (int)(WishScroll.VerticalOffset / 82) - 1);
            int end = Math.Min(wishPhotos.Count, first + (int)Math.Ceiling(WishScroll.ViewportHeight / 82) + 4);
            for (int i = first; i < end; i++)
            {
                var tile = wishPhotos[i];
                if (tile.Background is ImageBrush) continue;
                var photo = SmallPhoto((string)tile.Tag);
                if (photo != null) tile.Background = new ImageBrush(photo) { Stretch = Stretch.UniformToFill };
            }
        }
        private void WishTabClick(object sender, RoutedEventArgs e)
        {
            wishMode = int.Parse((string)((Button)sender).Tag);
            WishScroll.ScrollToTop();
            RefreshTravel();
        }

        private void WishQueryChanged(object sender, TextChangedEventArgs e)
        {
            if (records == null || WishNav.IsChecked != true) return;
            WishScroll.ScrollToTop();
            RefreshTravel();
        }

        private void ShowTripMap(object sender, RoutedEventArgs e)
        {
            if (travelItem == null) return;
            string id = travelItem.Id;
            MapState.SelectedIndex = 0;
            mapFilter = null;
            MapNav.IsChecked = true;
            Dispatcher.BeginInvoke(new Action(delegate {
                if (MapNav.IsChecked != true) return;
                var entry = filtered.FirstOrDefault(v => v.Record.Id == id);
                if (entry != null) FocusPlace(entry);
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private async void WishAllClick(object sender, RoutedEventArgs e)
        {
            if (Busy() || !WishAllButton.IsEnabled) return;
            isCapturing = true;
            WishAllButton.IsEnabled = false;
            try
            {
                int count = await Task.Run(() =>
                {
                    var rows = repository.LoadAll();
                    int added = 0;
                    foreach (var row in rows)
                    {
                        if (row.Trip != null || row.Wanted) continue;
                        row.Wanted = true;
                        added++;
                    }
                    if (added > 0) repository.SaveAll(rows);
                    return added;
                });
                LoadRecords();
                ShowStatus(count == 0 ? L.T("没有需要添加的壁纸") : L.T("已将 ") + count + L.T(" 张壁纸设为想去"));
            }
            catch (Exception error)
            {
                WishAllButton.IsEnabled = true;
                ShowStatus(L.T("添加失败：") + error.Message, 5);
            }
            finally { isCapturing = false; }
        }

        private void RefreshTravel()
        {
            var all = records.Where(r => r.Wanted || r.Trip != null).ToList();
            int pending = records.Count - all.Count;
            WishAllButton.IsEnabled = pending > 0;
            WishAllButton.Content = pending > 0 ? L.T("全部设为想去（") + pending + (L.IsEnglish ? ")" : "）") : L.T("全部设为想去");
            WishAllButton.Opacity = pending > 0 ? 1 : .55;
            WishAllButton.Visibility = WishQuery.Text.Trim().Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (travelItem != null) travelItem = all.FirstOrDefault(r => r.Id == travelItem.Id);
            int done = all.Count(r => r.Trip != null);
            double ratio = all.Count == 0 ? 0 : (double)done / all.Count;
            TravelTotals.Text = all.Count + L.Count(all.Count," 个心愿  ·  "," wish · ") + done + L.Count(done," 次抵达"," visit");
            TravelPercent.Text = ratio.ToString("0%");
            TravelBar.ScaleX = ratio;
            if (WishNav.IsChecked != true) return;
            string query = WishQuery.Text.Trim();
            var matches = all.Where(r => query.Length == 0 || MatchesSearch(r,query) ||
                (r.Trip != null && string.Join(" ",r.Trip.Place,r.Trip.Story,r.Trip.Company,r.Trip.Date)
                    .IndexOf(query,StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList();
            int visited = matches.Count(r => r.Trip != null);
            WishTab0.Content = L.T("全部  ") + matches.Count;
            WishTab1.Content = L.T("想去  ") + (matches.Count-visited);
            WishTab2.Content = L.T("已打卡  ") + visited;
            foreach (Button tab in new[] { WishTab0, WishTab1, WishTab2 })
            {
                bool active = (string)tab.Tag == wishMode.ToString();
                tab.Background = active ? Brushes.White : Brushes.Transparent;
                tab.FontWeight = active ? FontWeights.Bold : FontWeights.Normal;
                tab.Foreground = active ? Brushes.SaddleBrown : Brushes.DimGray;
            }
            int filter = wishMode;
            var visible = matches.Where(r => filter == 0 || (filter == 1 ? r.Trip == null : r.Trip != null)).ToList();
            WishSummary.Text = (query.Length == 0 ? L.T("我的清单") : L.T("搜索结果")) + "   ·   " + visible.Count;
            if (!visible.Contains(travelItem)) travelItem = visible.FirstOrDefault();
            WishList.Children.Clear(); wishPhotos.Clear();
            foreach (var item in visible)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                var tile = new Border { Width = 72, Height = 56, Tag = item.ImagePath,
                    CornerRadius = new CornerRadius(9), Background = Brushes.Bisque };
                wishPhotos.Add(tile);
                row.Children.Add(tile);
                var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10,0,0,0) };
                text.Children.Add(new TextBlock { Text = item.DisplayTitle, Width = 120, FontSize = 13,
                    Foreground = Brushes.Black, TextTrimming = TextTrimming.CharacterEllipsis });
                string place = item.Trip == null ? LocationLabel(item) : item.Trip.Place;
                string state = item.Trip == null ? L.T("想去") : L.T("已打卡");
                text.Children.Add(new TextBlock { Width=120, FontSize=11.5,
                    Text = state + (place == L.T("当前选择") ? "" : "  ·  " + place),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Foreground = item.Trip == null ? Brushes.SaddleBrown : Brushes.SeaGreen,
                    Margin = new Thickness(0,6,0,0) });
                row.Children.Add(text);
                var button = new Button { Style = (Style)FindResource("FilterPillStyle"), Height = 76,
                    Content = row, Padding = new Thickness(6), Margin = new Thickness(0,0,0,6),
                    Background = item == travelItem ? Brushes.White : Brushes.Transparent, ToolTip = item.DisplayTitle };
                button.Tag = item;
                button.Click += delegate {
                    if (travelItem == item) return;
                    travelItem = item;
                    foreach (Button choice in WishList.Children)
                        choice.Background = choice == button ? Brushes.White : Brushes.Transparent;
                    ShowTrip();
                    FadeIn(TripScroll);
                };
                WishList.Children.Add(button);
            }
            LoadWishPhotos();
            TravelEmptyTitle.Text = filter == 0 ? L.T("下一站，想去哪里？") : filter == 1 ? L.T("还没有待出发的心愿") : L.T("还没有打卡记录");
            TravelEmptyAction.Content = query.Length > 0 ? L.T("清空搜索") : L.T("去挑选壁纸");
            TravelEmptyNote.Text = query.Length > 0 ? L.T("试试其他关键词，或切换上方分类。") : L.T("在壁纸详情里点「想去」，也可以直接记录到访。");
            if (query.Length > 0) TravelEmptyTitle.Text = L.T("没有匹配的心愿");
            TravelEmpty.Visibility = travelItem == null ? Visibility.Visible : Visibility.Collapsed;
            TripActions.Visibility = TripScroll.Visibility = travelItem == null ? Visibility.Collapsed : Visibility.Visible;
            ShowTrip();
        }

        private void ShowTrip()
        {
            TripAlbum.Children.Clear();
            ThenPhoto.Source = NowPhoto.Source = null;
            if (travelItem == null) return;
            TripScroll.ScrollToTop();
            var trip = travelItem.Trip;
            ShareTrip.Visibility = trip == null ? Visibility.Collapsed : Visibility.Visible;
            TripKicker.Text = trip == null ? L.T("想去") : L.T("已打卡  ·  ") + trip.Date;
            TripKicker.Foreground = trip == null ? Brushes.SaddleBrown : Brushes.DarkGreen;
            TripBadge.Background = new SolidColorBrush(trip == null ? Color.FromRgb(255,235,203) : Color.FromRgb(223,242,232));
            TripMap.Visibility = CountryCatalog.Resolve(travelItem).Place == null ? Visibility.Collapsed : Visibility.Visible;
            SizeTripPhotos();
            TripTitle.Text = travelItem.DisplayTitle;
            string label = LocationLabel(travelItem);
            TripPlace.Text = trip == null ? (label == L.T("当前选择") ? L.T("地点待补充") : label) : trip.Place;
            ThenPhoto.Source = LoadImage(travelItem.ImagePath);
            ThenCaption.Text = L.T("壁纸  ·  ") + travelItem.CapturedAt.ToString("yyyy.MM.dd");
            VisitEdit.Content = trip == null ? L.T("我来过这里") : L.T("编辑打卡");
            VisitEdit.Tag = travelItem;
            RemoveTrip.Content = trip == null ? L.T("取消想去") : L.T("撤销打卡");
            PhotoColumn.Width = travelItem.VisitPhotos.Length == 0 ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            if (trip == null)
            {
                TripMilestone.Text = string.IsNullOrWhiteSpace(travelItem.DisplayStory) ? L.T("旅行日记") : L.T("图片故事");
                TripMemo.Text = string.IsNullOrWhiteSpace(travelItem.DisplayStory) ? L.T("抵达后，在这里留下旅行照片和感想。") : travelItem.DisplayStory;
                return;
            }
            DateTime day;
            DateTime.TryParseExact(trip.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
            int days = (day - travelItem.CapturedAt.Date).Days;
            TripMilestone.Text = days > 0 ? L.T("收藏风景 ") + days + L.Count(days," 天后，我来到了这里。"," day after saving this wallpaper.") :
                days == 0 ? L.T("记录壁纸的当天，我就来到了这里。") : L.T("曾经走过的地方，又在壁纸里遇见。");
            TripMemo.Text = L.T("到访于 ") + trip.Date + (string.IsNullOrWhiteSpace(trip.Company) ? "" : L.T("   ·   同行人  ") + trip.Company)
                + (string.IsNullOrWhiteSpace(trip.Story) ? "" : "\n\n" + trip.Story);
            NowCaption.Text = L.T("实拍  ·  ") + trip.Date.Replace('-', '.');
            if (travelItem.VisitPhotos.Length > 0) NowPhoto.Source = LoadImage(VisitImage(travelItem));
            if (travelItem.VisitPhotos.Length > 1)
                foreach (var name in travelItem.VisitPhotos)
                {
                    var file = JournalArchive.PhotoPath(name);
                    var thumb = new Image { Source = SmallPhoto(file), Width = 76, Height = 52, Stretch = Stretch.UniformToFill,
                        Cursor = Cursors.Hand, Margin = new Thickness(0,0,8,8) };
                    thumb.Tag = 8;
                    thumb.SizeChanged += RoundClip;
                    thumb.ToolTip = L.T("切换实拍照片");
                    thumb.Opacity = file == VisitImage(travelItem) ? 1 : .58;
                    thumb.MouseLeftButtonUp += delegate {
                        NowPhoto.Source = LoadImage(file);
                        foreach (Image tile in TripAlbum.Children) tile.Opacity = tile == thumb ? 1 : .58;
                        FadeIn(NowPhoto);
                    };
                    TripAlbum.Children.Add(thumb);
                }
        }

        private void TripPreview(object sender, MouseButtonEventArgs e)
        {
            PreviewImage(((Image)((Border)sender).Child).Source);
        }

        private void BrowseTrips(object sender, RoutedEventArgs e)
        {
            if (sender == TravelEmptyAction && WishQuery.Text.Length > 0) { WishQuery.Clear(); return; }
            var target = travelItem;
            GalleryNav.IsChecked = true;
            SearchTextBox.Clear();
            activeCountry = null;
            ApplyRecords(target);
        }

        private void OpenTrip(WallpaperRecord item)
        {
            wishMode = 0;
            WishQuery.Clear();
            travelItem = item;
            WishNav.IsChecked = true;
            RefreshTravel();
        }

        private void CheckIn(object sender, RoutedEventArgs e)
        {
            if (Busy()) return;
            var item = (WallpaperRecord)((Button)sender).Tag;
            if (item.Trip != null && sender != VisitEdit) { OpenTrip(item); return; }
            var editor = new VisitEditor(item, LocationLabel(item) == L.T("当前选择") ? "" : LocationLabel(item)) { Owner = this };
            if (editor.ShowDialog() == true) SaveTravel(item, true, editor.Result, editor.Files);
        }

        private void ToggleWish(object sender, RoutedEventArgs e)
        {
            var item = (WallpaperRecord)((Button)sender).Tag;
            SaveTravel(item, !item.Wanted, null, new List<string>());
        }

        private void RemoveTravel(object sender, RoutedEventArgs e)
        {
            if (travelItem == null || Busy()) return;
            bool visited = travelItem.Trip != null;
            if (visited && !JournalPrompt.Ask(this, L.T("撤销这次打卡？"),
                L.T("这张壁纸会回到「想去」。本次日记和实拍照片副本将被移除，原始照片会保留。"), L.T("撤销打卡"), true)) return;
            SaveTravel(travelItem, visited, null, new List<string>());
        }

        private async void SaveTravel(WallpaperRecord item, bool wanted, Visit visit, List<string> files)
        {
            if (Busy()) return;
            isCapturing = true;
            try
            {
                await Task.Run(() => StoreTravel(repository, item, wanted, visit, files));
                item.Wanted = wanted;
                item.Trip = visit;
                ApplyRecords(item);
                if (visit != null) OpenTrip(item);
                ShowStatus(visit != null ? L.T("打卡日记已保存") : wanted ? L.T("已加入旅行心愿") : L.T("已取消想去"));
            }
            catch (Exception error) { ShowStatus(L.T("保存失败：") + error.Message, 5); }
            finally { isCapturing = false; }
        }

        internal static void StoreTravel(WallpaperRepository repo, WallpaperRecord item, bool wanted, Visit visit, List<string> files)
        {
            var rows = repo.LoadAll();
            var current = rows.Single(r => r.Id == item.Id);
            var previous = current.VisitPhotos;
            var created = new List<string>();
            var names = new List<string>();
            try
            {
                foreach (string file in files)
                {
                    string existing = previous.FirstOrDefault(n => JournalArchive.PhotoPath(n) == file);
                    if (existing != null) { names.Add(existing); continue; }
                    string name = JournalArchive.NewPhoto(file);
                    string path = JournalArchive.PhotoPath(name);
                    File.Copy(file, path, false);
                    created.Add(path);
                    names.Add(name);
                }
                if (visit != null) visit.Photos = names.ToArray();
                current.Trip = visit;
                current.Wanted = wanted;
                repo.SaveAll(rows);
            }
            catch
            {
                foreach (var file in created) TryRemoveCopy(file);
                throw;
            }
            foreach (var name in previous.Except(names)) TryRemoveCopy(JournalArchive.PhotoPath(name));
        }

        private static void TryRemoveCopy(string file)
        {
            try { File.Delete(file); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}

