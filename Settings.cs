using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using WallpaperJournal.Services;

namespace WallpaperJournal
{
    public sealed class ThumbnailConverter : IValueConverter
    {
        public object Convert(object value, Type type, object parameter, CultureInfo culture)
        {
            string path = value as string;
            if (!File.Exists(path)) return null;
            string cache = Path.Combine(AppStorage.Cache, Path.GetFileName(path) + ".thumb");
            try
            {
                if (File.Exists(cache)) return Decode(cache);
            }
            catch (Exception) { /* Fall back to the original. */ }
            BitmapImage image;
            try { image = Decode(path); }
            catch (Exception) { return null; }
            try
            {
                Directory.CreateDirectory(AppStorage.Cache);
                var encoder = new JpegBitmapEncoder { QualityLevel = 85 };
                encoder.Frames.Add(BitmapFrame.Create(image));
                using (var file = File.Open(cache, FileMode.CreateNew)) encoder.Save(file);
            }
            catch (Exception) { /* A read-only cache must not hide the image. */ }
            return image;
        }

        static BitmapImage Decode(string path)
        {
            using (var file = File.OpenRead(path))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.StreamSource = file;
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = 440;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        public object ConvertBack(object value, Type type, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public partial class MainWindow
    {
        const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "GuangJiWallpaperJournal";
        readonly string command = "\"" + Forms.Application.ExecutablePath + "\"";
        JournalSettings prefs;
        bool updating, editing, quitting, registered;
        Forms.NotifyIcon tray;
        HwndSource source;
        int shortcutId = 300;

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr window, int id);

        void InitializeSettings()
        {
            try { prefs = JournalSettings.Load(); }
            catch (Exception ex)
            {
                JournalPrompt.Inform(this, L.T("无法加载设置"), L.T("请检查设置文件。\n") + ex.Message);
                Application.Current.Shutdown();
                return;
            }
            source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            source.AddHook(ShortcutMessage);
            Activated += delegate { RefreshSpotlight(); };
            RefreshSpotlight();
            PreviewKeyDown += ShortcutInput;
            PreviewMouseDown += delegate {
                if (editing && !ShortcutOption.IsMouseOver) EndShortcutEdit();
            };
            Deactivated += delegate { EndShortcutEdit(); };
            try
            {
                using (var run = Registry.CurrentUser.OpenSubKey(RunPath))
                    StartupOption.IsChecked = run != null && command.Equals(run.GetValue(RunName) as string, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                StartupOption.IsEnabled = false;
                StartupOption.ToolTip = L.T("系统限制读取开机启动项");
                System.Windows.Controls.ToolTipService.SetShowOnDisabled(StartupOption, true);
            }
            if (!BindShortcut(prefs.Shortcut)) ShowStatus(L.T("快捷键不可用，请在设置中重新指定"), 5);
            ApplySettings();
        }

        void ApplySettings()
        {
            updating = true;
            LanguageOption.SelectedIndex = prefs.Language == "zh" ? 1 : prefs.Language == "en" ? 2 : 0;
            CloseOption.SelectedIndex = prefs.Tray ? 1 : 0;
            GreetingOption.IsChecked = prefs.Greeting;
            GreetingText.Visibility = prefs.Greeting ? Visibility.Visible : Visibility.Collapsed;
            EnrichOption.IsChecked = prefs.Enrich;
            DuplicateOption.SelectedIndex = prefs.Duplicate;
            ShortcutOption.Content = registered ? prefs.Shortcut.Replace("+", " + ") :
                (string.IsNullOrEmpty(prefs.Shortcut) ? L.T("未启用") : L.T("快捷键不可用"));
            ClearShortcutButton.IsEnabled = !string.IsNullOrEmpty(prefs.Shortcut);
            ClearShortcutButton.Opacity = ClearShortcutButton.IsEnabled ? 1 : .5;
            FolderText.Text = AppStorage.ImagesDirectory;
            UpdateStoryStatus();
            updating = false;
        }

        void PreferenceChanged(object sender, RoutedEventArgs e)
        {
            if (updating || prefs == null) return;
            try
            {
                if (sender == StartupOption)
                {
                    using (var run = Registry.CurrentUser.CreateSubKey(RunPath))
                    {
                        if (StartupOption.IsChecked == true) run.SetValue(RunName, command);
                        else run.DeleteValue(RunName, false);
                    }
                    return;
                }
                var next = new JournalSettings {
                    Language = LanguageOption.SelectedIndex == 1 ? "zh" : LanguageOption.SelectedIndex == 2 ? "en" : "system",
                    Tray = CloseOption.SelectedIndex == 1, Greeting = GreetingOption.IsChecked == true,
                    Enrich = EnrichOption.IsChecked == true, Duplicate = DuplicateOption.SelectedIndex,
                    HideSpotlightNotice = prefs.HideSpotlightNotice,
                    Shortcut = prefs.Shortcut, Library = prefs.Library
                };
                next.Save();
                prefs = next;
                if (sender == EnrichOption)
                {
                    StopStorySync();
                    if (prefs.Enrich) { attemptedStories.Clear(); QueueStorySync(); }
                }
                if (sender == LanguageOption && L.Set(next.Language))
                {
                    SettingQuery.Clear();
                    GreetingText.Text = GreetingService.GetGreeting(DateTime.Now);
                    mapFilter = null;
                    ApplyRecords(selectedRecord);
                    ExitSelectionMode();
                    RefreshSpotlight();
                    RefreshUsage();
                    StatusToast.Visibility = Visibility.Collapsed;
                    if (tray != null)
                    {
                        tray.Text = L.T("光迹 · 壁纸日记");
                        tray.ContextMenuStrip.Items[0].Text = L.T("打开光迹");
                        tray.ContextMenuStrip.Items[1].Text = L.T("记录当前壁纸");
                        tray.ContextMenuStrip.Items[2].Text = L.T("退出");
                    }
                }
            }
            catch (Exception ex)
            {
                if (sender == StartupOption) StartupOption.IsChecked = !StartupOption.IsChecked;
                ShowStatus(L.T("设置保存失败：") + ex.Message, 5);
            }
            ApplySettings();
        }

        bool BindShortcut(string text)
        {
            int next = shortcutId == 300 ? 301 : 300;
            if (!string.IsNullOrEmpty(text))
            {
                KeyGesture gesture;
                try { gesture = (KeyGesture)new KeyGestureConverter().ConvertFromInvariantString(text); }
                catch { return false; }
                if (!RegisterHotKey(source.Handle, next, 0x4000 | (uint)gesture.Modifiers,
                    (uint)KeyInterop.VirtualKeyFromKey(gesture.Key))) return false;
            }
            if (registered) UnregisterHotKey(source.Handle, shortcutId);
            shortcutId = next;
            registered = !string.IsNullOrEmpty(text);
            return true;
        }

        IntPtr ShortcutMessage(IntPtr hwnd, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            if (message == 0x312 && registered && w.ToInt32() == shortcutId && IsEnabled)
            {
                handled = true;
                if (editing) EndShortcutEdit();
                else Dispatcher.BeginInvoke(new Action(() => RecordButton_Click(null, null)));
            }
            return IntPtr.Zero;
        }

        void EditShortcut(object sender, RoutedEventArgs e)
        {
            editing = true;
            ShortcutOption.Focus();
            ShortcutOption.Content = L.T("请按组合键");
            ShowStatus(L.T("按 Ctrl 或 Alt 加字母或数字，Esc 放弃修改"), 5);
        }

        void EndShortcutEdit()
        {
            if (!editing) return;
            editing = false;
            ApplySettings();
        }

        void ClearShortcut(object sender, RoutedEventArgs e)
        {
            SaveShortcut(string.Empty);
        }

        void ShortcutInput(object sender, KeyEventArgs e)
        {
            if (!editing) return;
            e.Handled = true;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape || key == Key.Tab)
            {
                EndShortcutEdit();
                e.Handled = key != Key.Tab;
                ShowStatus(L.T("已放弃修改"));
                return;
            }
            var mods = Keyboard.Modifiers;
            string text = "";
            if (key != Key.Delete)
            {
                if ((mods & (ModifierKeys.Control | ModifierKeys.Alt)) == 0 ||
                    !((key >= Key.A && key <= Key.Z) || (key >= Key.D0 && key <= Key.D9))) return;
                text = new KeyGestureConverter().ConvertToInvariantString(new KeyGesture(key, mods));
            }
            SaveShortcut(text);
        }

        void SaveShortcut(string text)
        {
            string old = prefs.Shortcut;
            if (text != old || !registered)
            {
                if (!BindShortcut(text)) { ShowStatus(L.T("该组合键已被占用，请换一个")); return; }
                prefs.Shortcut = text;
                try { prefs.Save(); ShowStatus(text.Length == 0 ? L.T("已取消快捷键") : L.T("快捷键已更新")); }
                catch { prefs.Shortcut = old; BindShortcut(old); ShowStatus(L.T("快捷键保存失败")); }
            }
            editing = false;
            ApplySettings();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (e.Cancel) return;
            if (!quitting && prefs != null && prefs.Tray)
            {
                if (tray == null)
                {
                    tray = new Forms.NotifyIcon {
                        Text = L.T("光迹 · 壁纸日记"), Icon = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath),
                        ContextMenuStrip = new Forms.ContextMenuStrip {
                            ShowImageMargin = false, BackColor = System.Drawing.Color.FromArgb(255,250,242),
                            ForeColor = System.Drawing.Color.FromArgb(65,43,27),
                            Padding = new Forms.Padding(6), Font = new System.Drawing.Font("Microsoft YaHei UI", 10)
                        }
                    };
                    tray.DoubleClick += delegate { RestoreWindow(); };
                    tray.ContextMenuStrip.Items.Add(L.T("打开光迹"), null, delegate { RestoreWindow(); });
                    tray.ContextMenuStrip.Items.Add(L.T("记录当前壁纸"), null, delegate { RecordButton_Click(null, null); });
                    tray.ContextMenuStrip.Items.Add(L.T("退出"), null, delegate { quitting = true; Close(); });
                    foreach (Forms.ToolStripItem entry in tray.ContextMenuStrip.Items)
                        entry.Padding = new Forms.Padding(10,6,22,6);
                }
                tray.Visible = true;
                e.Cancel = true;
                Hide();
            }
            else if (Busy()) { e.Cancel = true; quitting = false; }
            else
            {
                if (tray != null) { tray.Visible = false; tray.ContextMenuStrip.Dispose(); tray.Dispose(); }
                if (registered) UnregisterHotKey(source.Handle, shortcutId);
                if (source != null) source.RemoveHook(ShortcutMessage);
            }
        }

        void RestoreWindow()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            tray.Visible = false;
        }

        bool Busy()
        {
            if (isCapturing) ShowStatus(L.T("正在处理壁纸，请稍候再试"));
            return isCapturing;
        }

        private void FitSettings(object sender, SizeChangedEventArgs e)
        {
            if (e.NewSize.Height < 100) return;
            bool compact = e.NewSize.Height < 695;
            foreach (var hint in new[] { SettingHint0, SettingHint1, SettingHint2, SettingHint3 })
                hint.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            var groups = SettingGroups.Children;
            for (int i = 0; i < groups.Count; i += 2)
            {
                ((FrameworkElement)groups[i]).Margin = compact ? new Thickness(4,8,0,5) : new Thickness(4,11,0,7);
                var card = (System.Windows.Controls.Border)groups[i+1];
                foreach (FrameworkElement row in ((System.Windows.Controls.StackPanel)card.Child).Children)
                {
                    // Folder and storage usage always retain their second line.
                    string tag = (string)row.Tag;
                    bool data = tag.StartsWith("壁纸保存位置") || tag.StartsWith("存储空间");
                    bool hasHint = data || tag.StartsWith("开机") || tag.StartsWith("记录壁纸") ||
                        tag.StartsWith("自动获取") || tag.StartsWith("备份");
                    row.MinHeight = compact ? (data ? 48 : 36) : (hasHint ? 51 : 40);
                }
            }
        }

        private void PageShortcuts(object sender, KeyEventArgs e)
        {
            if (editing) return;
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
            {
                var input = WishPage.IsVisible ? WishQuery : SettingsView.IsVisible ? SettingQuery : null;
                if (input == null) return;
                input.Focus();
                input.SelectAll();
                e.Handled = true;
            }
            else if (MapPage.IsVisible && Keyboard.Modifiers == ModifierKeys.None &&
                !MapState.IsDropDownOpen && !MapCountry.IsDropDownOpen)
            {
                if (e.Key == Key.Escape && mapSelection != null) CloseDrawer(null,null);
                else if (e.Key == Key.D0 || e.Key == Key.NumPad0) ZoomAt(0,new Vector());
                else if (e.Key == Key.Add || e.Key == Key.OemPlus) ZoomAt(1.25,new Vector());
                else if (e.Key == Key.Subtract || e.Key == Key.OemMinus) ZoomAt(.8,new Vector());
                else return;
                e.Handled = true;
            }
        }

        private void ClearPageSearch(object sender, RoutedEventArgs e)
        {
            var input = (System.Windows.Controls.TextBox)((System.Windows.Controls.Button)sender).Tag;
            input.Clear();
            input.Focus();
        }

        private void PageSearchKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape) return;
            ((System.Windows.Controls.TextBox)sender).Clear();
            e.Handled = true;
        }

        private void SettingQueryChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (SettingGroups == null) return;
            string query = SettingQuery.Text.Trim();
            bool any = false;
            var groups = SettingGroups.Children;
            for (int i = 0; i < groups.Count; i += 2)
            {
                var heading = (FrameworkElement)groups[i];
                var card = (System.Windows.Controls.Border)groups[i+1];
                bool match = false;
                foreach (FrameworkElement row in ((System.Windows.Controls.StackPanel)card.Child).Children)
                {
                    string words = heading.Tag + " " + row.Tag + " " + L.English((string)heading.Tag) + " " + L.English((string)row.Tag);
                    bool hit = words.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;
                    row.Visibility = hit ? Visibility.Visible : Visibility.Collapsed;
                    match |= hit;
                }
                card.Visibility = heading.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                any |= match;
            }
            NoSettings.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
            SettingsPage.ScrollToTop();
        }

        private void SettingsHome(object sender, RoutedEventArgs e)
        {
            SettingQuery.Clear();
            SettingsPage.ScrollToTop();
        }

        void SettingsNavigation(object sender, RoutedEventArgs e)
        {
            bool open = SettingsNav.IsChecked == true;
            if (!open) EndShortcutEdit();
            SettingsView.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            GalleryPage.Visibility = open || WishNav.IsChecked == true || MapNav.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
            if (open)
            {
                ExitSelectionMode();
                CountryPopup.IsOpen = false;
                RefreshSpotlight();
                RefreshUsage();
            }
        }

        static string SizeText(long bytes)
        {
            return bytes >= 1073741824 ? (bytes / 1073741824d).ToString("0.##") + " GB" :
                bytes >= 1048576 ? (bytes / 1048576d).ToString("0.##") + " MB" :
                Math.Ceiling(bytes / 1024d) + " KB";
        }

        static FileInfo[] Thumbnails()
        {
            return Directory.Exists(AppStorage.Cache) ? new DirectoryInfo(AppStorage.Cache).GetFiles("*.thumb") : new FileInfo[0];
        }

        void RefreshUsage()
        {
            try
            {
                long cache = Thumbnails().Sum(f => f.Length);
                long size = new DirectoryInfo(AppStorage.ImagesDirectory).EnumerateFiles().Sum(f => f.Length)
                    + new DirectoryInfo(AppStorage.DataRoot).EnumerateFiles("*.json").Sum(f => f.Length);
                UsageText.Text = L.T("共用 ") + SizeText(size + cache) + L.T("   ·   缩略图缓存 ") + SizeText(cache);
                ClearButton.IsEnabled = cache > 0;
            }
            catch { UsageText.Text = L.T("暂时无法统计容量"); ClearButton.IsEnabled = false; }
        }

        void ClearCache(object sender, RoutedEventArgs e)
        {
            try
            {
                foreach (var file in Thumbnails()) file.Delete();
                ShowStatus(L.T("缩略图缓存已清理，原图已保留"));
            }
            catch { ShowStatus(L.T("部分缓存无法清理")); }
            RefreshUsage();
        }

        void OpenFolder(object sender, RoutedEventArgs e)
        {
            try { Process.Start("explorer.exe", "\"" + AppStorage.ImagesDirectory + "\""); }
            catch { ShowStatus(L.T("无法打开图片目录")); }
        }

        async Task RunStorage(string progress, Func<string> work, bool reload)
        {
            if (Busy()) return;
            isCapturing = true;
            StopStorySync();
            SettingsView.IsEnabled = false;
            ShowStatus(progress, 3600);
            try
            {
                string message = await Task.Run(work);
                if (reload) { attemptedStories.Clear(); ApplySettings(); LoadRecords(); }
                ShowStatus(message, 4);
            }
            catch (Exception ex) { ShowStatus(L.T("操作失败：") + ex.Message, 6); }
            finally { isCapturing = false; SettingsView.IsEnabled = true; RefreshUsage(); QueueStorySync(); }
        }

        async void ChangeFolder(object sender, RoutedEventArgs e)
        {
            using (var dialog = new Forms.FolderBrowserDialog { Description = L.T("选择存放资料库的父目录，将新建「光迹壁纸日记」文件夹") })
            {
                if (dialog.ShowDialog() != Forms.DialogResult.OK) return;
                string target = Path.Combine(dialog.SelectedPath, L.T("光迹壁纸日记"));
                if (!JournalPrompt.Ask(this, L.T("更改资料库位置？"), L.T("将全部图片和记录复制到\n") + target + L.T("\n校验后切换至新目录，原文件保留。"), L.T("复制并切换"))) return;
                await RunStorage(L.T("正在复制并校验资料库…"), () => {
                    JournalArchive.CopyLibrary(target, repository);
                    string previous = prefs.Library;
                    prefs.Library = target;
                    try { prefs.Save(); }
                    catch { prefs.Library = previous; throw; }
                    AppStorage.Library = target;
                    return L.T("资料库已切换，原文件已保留");
                }, true);
            }
        }

        async void ExportBackup(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog { Filter = L.T("光迹备份 (*.zip)|*.zip"), FileName = L.T("光迹备份-") + DateTime.Now.ToString("yyyyMMdd-HHmmss") };
            if (dialog.ShowDialog(this) != true) return;
            string path = dialog.FileName;
            if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { ShowStatus(L.T("请选择 ZIP 文件")); return; }
            await RunStorage(L.T("正在导出备份…"), () => { JournalArchive.Export(path, repository); return L.T("备份已导出"); }, false);
        }

        async void ImportBackup(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = L.T("光迹备份 (*.zip)|*.zip") };
            if (dialog.ShowDialog(this) != true) return;
            string path = dialog.FileName;
            if (!JournalPrompt.Ask(this, L.T("导入备份？"), L.T("备份中的壁纸和日记会合并到当前资料库。已有记录会保留，重复编号会跳过。"), L.T("合并备份"))) return;
            await RunStorage(L.T("正在校验并导入备份…"), () => {
                int imported = JournalArchive.Import(path, repository);
                return L.T("已导入 ") + imported + L.Count(imported, " 条新记录", " new entry");
            }, true);
        }
    }
}
