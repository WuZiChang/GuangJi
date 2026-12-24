using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using WallpaperJournal.Models;
using WallpaperJournal.Services;

namespace WallpaperJournal
{
    public partial class MainWindow
    {
        private readonly HashSet<string> attemptedStories = new HashSet<string>();
        private CancellationTokenSource storySync;
        private bool syncClosed;
        private bool requestedSync;

        private static bool Eligible(WallpaperRecord row)
        {
            return !row.Edited && !row.HasBilingual && BingStories.IdFrom(row.SourceUrl) != null;
        }

        private static string StoryKey(WallpaperRecord row)
        {
            return row.Id + ":" + BingStories.IdFrom(row.SourceUrl);
        }

        private void UpdateStoryStatus()
        {
            int missing = records.Count(Eligible);
            int cached = records.Count(x => x.HasBilingual);
            bool enabled = prefs != null && prefs.Enrich;
            SyncStories.IsEnabled = enabled && storySync == null && missing > 0;
            StoryProgress.Text = !enabled || cached + missing == 0 ? "" :
                (storySync == null ? L.T("已缓存 ") : L.T("补全中 ")) + cached + "/" + (cached + missing);
        }

        private void RetryStories(object sender, RoutedEventArgs args)
        {
            if (prefs == null || !prefs.Enrich || storySync != null) return;
            requestedSync = true;
            attemptedStories.Clear();
            QueueStorySync();
        }

        private void StopStorySync()
        {
            requestedSync = false;
            var running = storySync;
            storySync = null;
            if (running != null) running.Cancel();
        }

        private void QueueStorySync()
        {
            if (syncClosed || prefs == null) return;
            UpdateStoryStatus();
            if (!prefs.Enrich || storySync != null || !records.Any(x => Eligible(x) && !attemptedStories.Contains(StoryKey(x)))) return;
            storySync = new CancellationTokenSource();
            UpdateStoryStatus();
            RunStorySync(storySync);
        }

        // Never send a user's paths, captions, journal, query text or image bytes to Bing.
        // Resolve both locales by public Spotlight ID, then merge on the dispatcher.
        private async void RunStorySync(CancellationTokenSource owner)
        {
            var token = owner.Token;
            var fetched = new Dictionary<string,BingStories>();
            int saved = 0;
            try
            {
                while (!token.IsCancellationRequested && prefs.Enrich)
                {
                    if (isCapturing || !IsEnabled) { await Task.Delay(150, token); continue; }
                    var target = records.FirstOrDefault(x => Eligible(x) && !attemptedStories.Contains(StoryKey(x)));
                    if (target == null) break;
                    string id = BingStories.IdFrom(target.SourceUrl);
                    string key = StoryKey(target);
                    string root = AppStorage.DataRoot;
                    BingStories pair;
                    if (!fetched.TryGetValue(id, out pair))
                    {
                        try { pair = await Task.Run(() => BingStories.Fetch(id, token), token); }
                        catch (OperationCanceledException) { if (token.IsCancellationRequested) return; pair = null; }
                        catch (Exception) { pair = null; } // Offline or unsupported page: keep original fields.
                        fetched[id] = pair;
                    }
                    while (isCapturing || !IsEnabled) await Task.Delay(150, token);
                    token.ThrowIfCancellationRequested();
                    if (!prefs.Enrich || root != AppStorage.DataRoot) return;
                    var current = records.FirstOrDefault(x => StoryKey(x) == key && x.Sha256 == target.Sha256);
                    if (current == null || !Eligible(current)) continue;
                    attemptedStories.Add(key);
                    if (pair == null || !pair.Matches(current)) continue;
                    if (repository.StorePair(current, pair))
                    {
                        saved++;
                        current.NotifyStory();
                        if (mapSelection != null && mapSelection.Record == current && MapDrawer.Visibility == Visibility.Visible)
                        {
                            DrawerTitle.Text = current.DisplayTitle;
                            DrawerStory.Text = (current.Trip == null || string.IsNullOrWhiteSpace(current.Trip.Story)
                                ? "" : current.Trip.Story + "\n\n") + current.DisplayStory;
                        }
                        if (current == selectedRecord)
                        {
                            HeroTitleText.Text = DetailsTitleText.Text = current.DisplayTitle;
                            DetailsStoryText.Text = current.DisplayStory;
                        }
                        UpdateStoryStatus();
                    }
                }
                if (saved > 0 && !token.IsCancellationRequested)
                {
                    RefreshTravel();
                    if (!isSelectionMode && SearchTextBox.Text.Length > 0) RefreshVisibleRecords(selectedRecord);
                    else
                    {
                        int count = visibleRecords.Count(item => !string.IsNullOrWhiteSpace(item.DisplayStory));
                        RecentSummary.Text = visibleRecords.Count + L.T(" 张壁纸  ·  ") + count + L.Count(count, " 篇故事", " story");
                    }
                    if (MapNav.IsChecked == true && MapDrawer.Visibility != Visibility.Visible) PopulateMap();
                }
                if (requestedSync)
                    ShowStatus(L.T("本次补全 ") + saved + L.T("，仍待补全 ") + records.Count(Eligible), 4);
            }
            catch (OperationCanceledException) { }
            catch (Exception) { if (!syncClosed) ShowStatus(L.T("双语缓存保存失败，原文已保留"), 4); }
            finally
            {
                if (storySync == owner)
                {
                    storySync = null;
                    requestedSync = false;
                    UpdateStoryStatus();
                }
                owner.Dispose();
            }
        }
    }
}
