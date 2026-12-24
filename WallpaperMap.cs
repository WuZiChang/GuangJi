using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WallpaperJournal.Models;
using WallpaperJournal.Services;

namespace WallpaperJournal
{
    public partial class MainWindow
    {
        private class Entry
        {
            public WallpaperRecord Record;
            public CountryCatalog.Place Place;
            public string Country;
            public BitmapSource Photo;
            public Border StripPhoto;
        }
        private List<Entry> locations = new List<Entry>();
        private List<Entry> filtered = new List<Entry>();
        private double magnification = 1;
        private Vector offset;
        private Point lastMouse;
        private string mapFilter;

        private void MapNavigation(object sender, RoutedEventArgs e)
        {
            bool open = MapNav.IsChecked == true;
            GalleryPage.Visibility = open || WishNav.IsChecked == true || SettingsNav.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
            MapPage.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            if (open)
            {
                ExitSelectionMode();
                CountryPopup.IsOpen = false;
                PopulateMap();
            }
        }

        private void MapStateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (records == null || MapNav.IsChecked != true) return;
            mapFilter = null;
            PopulateMap();
        }

        private void PopulateMap()
        {
            locations.Clear();
            foreach (var item in records)
            {
                if (MapState.SelectedIndex == 1 && (!item.Wanted || item.Trip != null)) continue;
                if (MapState.SelectedIndex == 2 && item.Trip == null) continue;
                var location = CountryCatalog.Resolve(item);
                locations.Add(new Entry { Record = item, Place = location.Place,
                    Country = L.T(location.Country) });
            }
            var options = locations.Select(a => a.Country).Distinct().OrderBy(s => s).ToList();
            options.Insert(0,L.T("全部国家"));
            if (locations.Any(a => a.Place == null)) options.Add(L.T("待定位"));
            string previous = mapFilter;
            MapCountry.SelectedIndex = -1;
            MapCountry.ItemsSource = options;
            MapCountry.SelectedIndex = Math.Max(0, options.IndexOf(previous));
        }
        private void MapFilterChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MapCountry.SelectedIndex < 0) return;
            bool changed = mapFilter != (string)MapCountry.SelectedItem;
            mapFilter = (string)MapCountry.SelectedItem;
            filtered = locations.Where(a => mapFilter == L.T("全部国家") || a.Country == mapFilter ||
                (mapFilter == L.T("待定位") && a.Place == null)).ToList();
            int missing = filtered.Count(a => a.Place == null);
            MapSummary.Text = filtered.Count + L.T(" 张壁纸   /   ") + (filtered.Count - missing) + L.T(" 张已定位   /   ") + missing + L.T(" 张待定位");
            MapHint.Text = filtered.Count == 0 ? L.T("暂无地点") : L.T("地点索引");
            MapList.Children.Clear();
            PlaceStrip.ScrollToLeftEnd();
            foreach (Entry entry in filtered)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                entry.StripPhoto = new Border { Width = 52, Height = 38, CornerRadius = new CornerRadius(7), Background = Brushes.Bisque };
                row.Children.Add(entry.StripPhoto);
                var labels = new StackPanel { Margin = new Thickness(9,0,0,0), VerticalAlignment = VerticalAlignment.Center };
                labels.Children.Add(new TextBlock { Text = entry.Place == null ? L.T("待定位") : entry.Place.Label, Width = 102,
                    Foreground = Brushes.SaddleBrown, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
                labels.Children.Add(new TextBlock { Text = entry.Record.DisplayTitle, Width = 102, FontSize = 11,
                    Margin = new Thickness(0,3,0,0), TextTrimming = TextTrimming.CharacterEllipsis });
                row.Children.Add(labels);
                var button = new Button { Content = row, Tag = entry, Width = 180, Height = 54, Padding = new Thickness(8,4,8,4),
                    Style = (Style)FindResource("FilterPillStyle"), ToolTip = entry.Place == null ? entry.Record.DisplayTitle : entry.Place.Description + "\n" + entry.Record.DisplayTitle };
                button.Click += delegate { FocusPlace(entry); };
                MapList.Children.Add(button);
            }
            LoadPlaceStrip();
            if (changed) { magnification = 1; offset = new Vector(); }
            CloseDrawer(null,null);
        }

        private void FocusPlace(Entry entry)
        {
            if (entry.Place != null)
            {
                magnification = Math.Max(2.6, magnification);
                double scale = Math.Min(MapSurface.ActualWidth/1200, MapSurface.ActualHeight/530)*magnification;
                offset = new Vector((600-entry.Place.Position.X)*scale-155, (265-entry.Place.Position.Y)*scale);
            }
            ShowDrawer(entry, filtered.Where(a => a == entry || (entry.Place != null && a.Place != null &&
                a.Place.Position == entry.Place.Position)).ToList());
        }

        private void MarkPlace()
        {
            foreach (Button button in MapList.Children)
            {
                bool selected = button.Tag == mapSelection;
                button.Background = selected ? Brushes.Bisque : Brushes.White;
                if (selected) button.BringIntoView();
            }
        }

        private void ScrollPlaces(object sender, RoutedEventArgs e)
        {
            PlaceStrip.ScrollToHorizontalOffset(PlaceStrip.HorizontalOffset +
                int.Parse((string)((Button)sender).Tag)*Math.Max(180,PlaceStrip.ViewportWidth-180));
        }
        private void PlaceWheel(object sender, MouseWheelEventArgs e)
        {
            PlaceStrip.ScrollToHorizontalOffset(PlaceStrip.HorizontalOffset - Math.Sign(e.Delta)*185);
            e.Handled = true;
        }
        private void LoadPlaceStrip()
        {
            // The strip uses fixed 180 px buttons with an 8 px trailing margin.
            int first = Math.Max(0, (int)(PlaceStrip.HorizontalOffset / 188) - 1);
            int end = Math.Min(filtered.Count, first + (int)Math.Ceiling(PlaceStrip.ViewportWidth / 188) + 4);
            for (int i = first; i < end; i++)
            {
                var entry = filtered[i];
                if (entry.StripPhoto.Background is ImageBrush) continue;
                var photo = Thumb(entry);
                if (photo != null) entry.StripPhoto.Background = new ImageBrush(photo) { Stretch = Stretch.UniformToFill };
            }
        }

        private void StripChanged(object sender, ScrollChangedEventArgs e)
        {
            LoadPlaceStrip();
            MapBack.IsEnabled = PlaceStrip.HorizontalOffset > 0;
            MapForward.IsEnabled = PlaceStrip.HorizontalOffset < PlaceStrip.ScrollableWidth - .5;
            MapBack.Opacity = MapBack.IsEnabled ? 1 : .3;
            MapForward.Opacity = MapForward.IsEnabled ? 1 : .3;
        }
        private void DrawerPreview(object sender, MouseButtonEventArgs e) { MapPreview(sender,e); }

        private void OpenMapRecord(Entry entry)
        {
            GalleryNav.IsChecked = true;
            SearchTextBox.Clear();
            activeCountry = null;
            ApplyRecords(entry.Record);
        }

        private static ImageSource Thumb(Entry entry)
        {
            if (entry.Record.VisitPhotos.Length > 0 && entry.Photo == null)
                entry.Photo = SmallPhoto(VisitImage(entry.Record));
            if (entry.Photo != null) return entry.Photo;
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 180;
                bitmap.UriSource = new Uri(entry.Record.ImagePath);
                bitmap.EndInit();
                bitmap.Freeze();
                entry.Photo = bitmap;
            }
            catch (Exception) { return null; }
            return entry.Photo;
        }

        private Entry mapSelection;

        private void ShowDrawer(Entry entry, List<Entry> group)
        {
            bool opening = MapDrawer.Visibility != Visibility.Visible;
            mapSelection = entry;
            MarkPlace();
            BindTripActions(entry.Record, MapWish, MapCheck);
            DrawerImage.Source = LoadImage(VisitImage(entry.Record)) ?? LoadImage(entry.Record.ImagePath);
            DrawerTitle.Text = entry.Record.DisplayTitle;
            DrawerLocation.Text = entry.Place == null ? L.T("待定位") : LocationLabel(entry.Record);
            DrawerDate.Text = entry.Record.DisplayDate;
            DrawerStory.Text = string.IsNullOrWhiteSpace(entry.Record.DisplayStory) ? L.T("暂无图片故事") : entry.Record.DisplayStory;
            DrawerCredit.Text = entry.Record.Copyright;
            if (entry.Record.Trip != null)
            {
                var trip = entry.Record.Trip;
                DrawerDate.Text = L.T("已打卡  ·  ") + trip.Date;
                DrawerLocation.Text = trip.Place + L.T("  ·  地图标记为壁纸地点");
                DrawerStory.Text = (string.IsNullOrWhiteSpace(trip.Story) ? "" : trip.Story + "\n\n") + DrawerStory.Text;
            }
            NearbyList.Children.Clear();
            if (group.Count > 1)
            {
                NearbyList.Children.Add(new TextBlock { Text = L.T("此处共 ") + group.Count + L.T(" 张壁纸"), Foreground = Brushes.SaddleBrown });
                foreach (var item in group)
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal };
                    row.Children.Add(new Image { Width = 42, Height = 26, Stretch = Stretch.UniformToFill, Source = Thumb(item) });
                    row.Children.Add(new TextBlock { Text = item.Record.DisplayTitle, Width = 160, Margin = new Thickness(8,0,0,0),
                        VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
                    var button = new Button { Content = row, Style = (Style)FindResource("FilterPillStyle"),
                        Padding = new Thickness(4,0,4,0), Margin = new Thickness(0,4,0,0),
                        Background = item == entry ? Brushes.Bisque : Brushes.Transparent };
                    button.Click += delegate { ShowDrawer(item, group); };
                    NearbyList.Children.Add(button);
                }
            }
            DrawerScroll.ScrollToTop();
            MapDrawer.Visibility = Visibility.Visible;
            ZoomTools.Margin = new Thickness(16,16,324,16);
            if (opening && SystemParameters.ClientAreaAnimation)
                MapDrawer.RenderTransform.BeginAnimation(TranslateTransform.XProperty,
                    new System.Windows.Media.Animation.DoubleAnimation(310,0,TimeSpan.FromMilliseconds(190)));
            DrawMap();
        }

        private void CloseDrawer(object sender, RoutedEventArgs e)
        {
            mapSelection = null;
            MarkPlace();
            DrawerImage.Source = null;
            NearbyList.Children.Clear();
            MapDrawer.Visibility = Visibility.Collapsed;
            ZoomTools.Margin = new Thickness(16);
            DrawMap();
        }

        private void MapPreview(object sender, RoutedEventArgs e) { PreviewImage(DrawerImage.Source); }
        private void MapDetails(object sender, RoutedEventArgs e) { if (mapSelection != null) OpenMapRecord(mapSelection); }

        private sealed class Cluster
        {
            public Point Center;
            public List<Entry> Items = new List<Entry>();
            public void Add(Entry entry)
            {
                Items.Add(entry);
                Center += (entry.Place.Position - Center) / Items.Count;
            }
        }

        private List<Cluster> GroupMarkers(double scale)
        {
            var groups = new List<Cluster>();
            double range = MapPhotos.IsChecked == true ? 58 : 32;
            foreach (var entry in filtered.Where(i => i.Place != null).OrderBy(i => i.Place.Position.X))
            {
                var group = groups.FirstOrDefault(g =>
                    (g.Center - entry.Place.Position).Length * scale < range);
                if (group == null) { group = new Cluster(); groups.Add(group); }
                group.Add(entry);
            }
            return groups;
        }

        private void ActivateCluster(Cluster group)
        {
            if (group.Items.Count > 1 && magnification < 8 &&
                group.Items.Any(item => item.Place.Position != group.Items[0].Place.Position))
            {
                CloseDrawer(null,null);
                double w = MapSurface.ActualWidth, h = MapSurface.ActualHeight;
                double unit = Math.Min(w/1200,h/530);
                do { magnification = Math.Min(8, magnification * 1.65); }
                while (magnification < 8 && GroupMarkers(unit * magnification).Any(g =>
                    g.Items.Contains(group.Items[0]) && group.Items.All(g.Items.Contains)));
                offset = (new Point(600,265) - group.Center) * (unit * magnification);
                DrawMap();
                return;
            }
            ShowDrawer(group.Items[0],group.Items);
        }

        private void AddMarker(Border target, Cluster group, Point origin, int layer)
        {
            Canvas.SetLeft(target,origin.X);
            Canvas.SetTop(target,origin.Y);
            Panel.SetZIndex(target,layer);
            target.Cursor = Cursors.Hand;
            target.ToolTip = group.Items.Count == 1 ? group.Items[0].Record.TravelState + " · " + group.Items[0].Place.Description :
                group.Items.Count + L.T(" 张壁纸 · 点击展开");
            target.RenderTransformOrigin = new Point(.5,.5);
            target.MouseEnter += delegate {
                Panel.SetZIndex(target,10);
                target.RenderTransform = new ScaleTransform(1.055,1.055);
            };
            target.MouseLeave += delegate {
                Panel.SetZIndex(target,layer);
                target.RenderTransform = Transform.Identity;
            };
            target.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs args) {
                args.Handled = true;
                ActivateCluster(group);
            };
            Markers.Children.Add(target);
        }

        private static Rect CardSlot(Point point, double w, double h, List<Rect> occupied)
        {
            foreach (double rise in new double[]{-94,16,-40,-144,64})
                foreach (double shift in new double[]{20,-144,-62})
                {
                    var box = new Rect(point.X + shift,point.Y + rise,124,84);
                    if (box.Left < 5 || box.Top < 5 || box.Right > w-5 || box.Bottom > h-5) continue;
                    if (!occupied.Any(other => other.IntersectsWith(box)))
                    {
                        occupied.Add(Rect.Inflate(box,5,5));
                        return box;
                    }
                }
            return Rect.Empty;
        }

        private void DrawMap()
        {
            double w = MapSurface.ActualWidth, h = MapSurface.ActualHeight;
            if (w < 100 || h < 90 || MapPage.Visibility != Visibility.Visible) return;
            MapScale.Text = magnification.ToString("0.#") + "×";
            double scale = Math.Min(w/1200,h/530)*magnification;
            World.Width = 1200*scale;
            World.Height = 530*scale;
            double dx = Math.Max(0,(World.Width-w)/2), dy = Math.Max(0,(World.Height-h)/2);
            offset.X = Math.Max(-dx,Math.Min(dx,offset.X));
            offset.Y = Math.Max(-dy,Math.Min(dy,offset.Y));
            double left = (w-World.Width)/2+offset.X, top = (h-World.Height)/2+offset.Y;
            // Keep an eastern selection visible without changing the saved pan.
            if (mapSelection != null && mapSelection.Place != null)
            {
                double selectedX = left + mapSelection.Place.Position.X * scale;
                left -= Math.Max(0, selectedX - (w - 405));
            }
            Canvas.SetLeft(World,left);
            Canvas.SetTop(World,top);
            Markers.Children.Clear();
            var occupied = new List<Rect>();
            double edge = w - ZoomTools.Margin.Right;
            occupied.Add(new Rect(edge-50,h-172,58,172));
            occupied.Add(new Rect(0,0,285,54));
            if (MapDrawer.Visibility == Visibility.Visible) occupied.Add(new Rect(w-320,0,320,h));
            var groups = GroupMarkers(scale);
            var points = groups.ToDictionary(g => g, g => new Point(left+g.Center.X*scale,top+g.Center.Y*scale));
            foreach (var p in points.Values) occupied.Add(new Rect(p.X-15,p.Y-15,30,30));
            var rust = new SolidColorBrush(Color.FromRgb(169,73,29));
            foreach (var group in groups.OrderByDescending(g => g.Items.Contains(mapSelection)))
            {
                Point p = points[group];
                if (p.X<0 || p.X>w || p.Y<0 || p.Y>h) continue;
                bool selected = group.Items.Contains(mapSelection);
                Entry first = selected ? mapSelection : group.Items.OrderByDescending(i => i.Record.Trip != null).ThenByDescending(i => i.Record.Wanted).First();
                int count = group.Items.Count;
                var color = first.Record.Trip != null ? Brushes.SeaGreen : first.Record.Wanted ? Brushes.DarkOrange : Brushes.SlateGray;
                if (group.Items.Any(a => a.Record.TravelState != first.Record.TravelState)) color = rust;
                double size = count > 1 ? (count > 99 ? 36 : 28) : 16;
                var dot = new Border { Width=size, Height=size, CornerRadius=new CornerRadius(size/2),
                    Background=color, BorderThickness=new Thickness(2), BorderBrush=Brushes.White };
                if (selected) dot.Effect = new System.Windows.Media.Effects.DropShadowEffect {
                    Color=Colors.DarkOrange, ShadowDepth=0, BlurRadius=16, Opacity=1 };
                if (count>1) dot.Child = new TextBlock { Text=count.ToString(), Foreground=Brushes.White,
                    HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center, FontWeight=FontWeights.Bold };
                AddMarker(dot,group,new Point(p.X-size/2,p.Y-size/2),3);
                if (MapPhotos.IsChecked != true) continue;
                Rect box = CardSlot(p,w,h,occupied);
                if (box.IsEmpty) continue;
                Markers.Children.Add(new Line { X1=p.X,Y1=p.Y,X2=box.X+62,Y2=box.Y+42,Stroke=color,Opacity=.65,IsHitTestVisible=false });
                var body = new StackPanel();
                var photo = Thumb(first);
                body.Children.Add(new Border { Height=53, CornerRadius=new CornerRadius(7),
                    Background=photo == null ? Brushes.Bisque : (Brush)new ImageBrush(photo) { Stretch=Stretch.UniformToFill } });
                string label = first.Place.CountryOnly ? first.Place.Label : first.Place.DisplayName + " · " + first.Country;
                if (count > 1)
                {
                    string region = group.Items.All(i => i.Country == first.Country) ? first.Country : L.T("附近");
                    label = region + " · " + count + L.T(" 张");
                }
                body.Children.Add(new TextBlock { Text=label, Foreground=Brushes.SaddleBrown, FontSize=11,
                    Margin=new Thickness(0,3,0,0), TextAlignment=TextAlignment.Center, TextTrimming=TextTrimming.CharacterEllipsis });
                var card = new Border { Width=124, Height=84, Child=body, Padding=new Thickness(4),
                    BorderThickness=new Thickness(2), BorderBrush=selected ? rust : Brushes.White,
                    Background=Brushes.White, CornerRadius=new CornerRadius(12),
                    Effect=new System.Windows.Media.Effects.DropShadowEffect { Color=Colors.SaddleBrown, BlurRadius=12, ShadowDepth=3, Opacity=.21 } };
                AddMarker(card,group,box.TopLeft,2);
            }
        }

        private void MapResized(object sender,SizeChangedEventArgs e) { RoundClip(sender,e); DrawMap(); }
        private void DrawMapEvent(object sender,RoutedEventArgs e) { DrawMap(); }
        private void MapDown(object sender,MouseButtonEventArgs e) { if (e.ClickCount == 2) { ZoomAt(1.6,e.GetPosition(MapSurface)-new Point(MapSurface.ActualWidth/2,MapSurface.ActualHeight/2)); return; } lastMouse=e.GetPosition(MapSurface); MapSurface.CaptureMouse(); }
        private void MapUp(object sender,MouseButtonEventArgs e) { MapSurface.ReleaseMouseCapture(); }
        private void MapMove(object sender,MouseEventArgs e)
        {
            if(!MapSurface.IsMouseCaptured) return;
            if (mapSelection != null) CloseDrawer(null,null);
            Point now=e.GetPosition(MapSurface);
            offset+=now-lastMouse;
            lastMouse=now;
            DrawMap();
        }
        private void MapZoom(object sender,RoutedEventArgs e)
        {
            // Returning to world view preserves both filters.
            ZoomAt(double.Parse((string)((Button)sender).Tag,CultureInfo.InvariantCulture),new Vector());
        }
        private void MapWheel(object sender,MouseWheelEventArgs e)
        {
            ZoomAt(e.Delta>0?1.25:.8,e.GetPosition(MapSurface)-new Point(MapSurface.ActualWidth/2,MapSurface.ActualHeight/2));
        }
        private void ZoomAt(double factor,Vector pivot)
        {
            if (mapSelection != null) CloseDrawer(null,null);
            double old=magnification;
            magnification=Math.Min(8,Math.Max(1,old*factor));
            offset=magnification==1?new Vector():pivot+(offset-pivot)*(magnification/old);
            DrawMap();
        }
    }
}

