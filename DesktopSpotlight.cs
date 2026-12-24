using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace WallpaperJournal
{
    public partial class MainWindow
    {
        private enum DesktopMode { Unknown, Enabled, Disabled, Restricted, Unsupported }
        private bool spotlightDismissed;

        private static DesktopMode ClassifyDesktop(int build, int revision, int mode, bool restricted)
        {
            if (restricted) return DesktopMode.Restricted;
            if (mode == 3) return DesktopMode.Enabled;
            if (build <= 0) return DesktopMode.Unknown;
            if (build < 19045) return DesktopMode.Unsupported;
            // During the initial rollout the option was not present on every device.
            if ((build < 22000 && (build != 19045 || revision < 4239)) ||
                (build == 22000 && revision < 708)) return DesktopMode.Unknown;
            return mode >= 0 && mode <= 2 ? DesktopMode.Disabled : DesktopMode.Unknown;
        }

        private static DesktopMode ReadDesktopMode()
        {
            const string policies = @"Software\Policies\Microsoft\Windows\CloudContent";
            try
            {
                foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
                {
                    using (var policy = hive.OpenSubKey(policies))
                    {
                        if (policy != null && (Equals(policy.GetValue("DisableSpotlightCollectionOnDesktop"),1) ||
                            Equals(policy.GetValue("DisableWindowsSpotlightFeatures"),1))) return DesktopMode.Restricted;
                    }
                    using (var policy = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Policies\ActiveDesktop"))
                    {
                        if (policy != null && Equals(policy.GetValue("NoChangingWallPaper"),1)) return DesktopMode.Restricted;
                    }
                }
                using (var version = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                using (var wallpaper = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers"))
                {
                    if (version == null) return DesktopMode.Unknown;
                    int build;
                    int.TryParse(Convert.ToString(version.GetValue("CurrentBuildNumber")), out build);
                    object type = wallpaper == null ? null : wallpaper.GetValue("BackgroundType");
                    return ClassifyDesktop(build, Convert.ToInt32(version.GetValue("UBR",0)),
                        type is int ? (int)type : -1, false);
                }
            }
            catch (Exception) { return DesktopMode.Unknown; }
        }

        private void RefreshSpotlight()
        {
            if (prefs != null) DisplaySpotlight(ReadDesktopMode());
        }

        private void DisplaySpotlight(DesktopMode mode)
        {
            bool off = mode == DesktopMode.Disabled;
            bool unavailable = mode == DesktopMode.Restricted || mode == DesktopMode.Unsupported;
            SpotlightNotice.Visibility = off && !spotlightDismissed && !prefs.HideSpotlightNotice
                ? Visibility.Visible : Visibility.Collapsed;
            RestoreNotice.Visibility = prefs.HideSpotlightNotice || spotlightDismissed ? Visibility.Visible : Visibility.Collapsed;
            SpotlightSettingsButton.Content = off ? L.T("去开启") : L.T("背景设置");
            SpotlightStatus.Foreground = mode == DesktopMode.Enabled ? Brushes.SeaGreen : Brushes.SaddleBrown;
            SpotlightStatus.Text = mode == DesktopMode.Enabled ? L.T("已开启") : off ? L.T("未开启") :
                mode == DesktopMode.Restricted ? L.T("系统策略限制") :
                mode == DesktopMode.Unsupported ? L.T("当前版本不支持") : L.T("状态未知");
            if (unavailable) SpotlightStatus.Text += L.T("，可使用本地导入");
        }

        private void DismissSpotlight(object sender, RoutedEventArgs e)
        {
            spotlightDismissed = true;
            RefreshSpotlight();
        }

        private void DisableSpotlightNotice(object sender, RoutedEventArgs e) { SetSpotlightNotice(true); }
        private void RestoreSpotlightNotice(object sender, RoutedEventArgs e) { SetSpotlightNotice(false); }

        private void SetSpotlightNotice(bool hide)
        {
            bool previous = prefs.HideSpotlightNotice;
            prefs.HideSpotlightNotice = hide;
            try { prefs.Save(); }
            catch (Exception ex)
            {
                prefs.HideSpotlightNotice = previous;
                ShowStatus(L.T("提醒设置保存失败：") + ex.Message);
                return;
            }
            spotlightDismissed = false;
            RefreshSpotlight();
            ShowStatus(hide ? L.T("已关闭提醒，可在设置中恢复") : L.T("已恢复聚焦提醒"));
        }

        private void OpenBackground(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("ms-settings:personalization-background") { UseShellExecute = true });
            }
            catch (Exception)
            {
                JournalPrompt.Inform(this, L.T("桌面背景"), L.T("请打开 Windows 设置 → 个性化 → 背景，选择「Windows 聚焦」。\n如果没有该选项，仍可使用本地图片导入。"));
            }
        }
    }
}
