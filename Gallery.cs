using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WallpaperJournal.Models;
using WallpaperJournal.Services;

namespace WallpaperJournal
{
    public partial class MainWindow
    {
        private void RoundClip(object sender, SizeChangedEventArgs e)
        {
            var element = (FrameworkElement)sender;
            double radius = Convert.ToDouble(element.Tag);
            element.Clip = new RectangleGeometry(new Rect(e.NewSize), radius, radius);
        }

        private UniformGrid tiles;

        private void ClearSearch(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();
            SearchTextBox.Focus();
        }

        private void ViewportChanged(object sender, SizeChangedEventArgs e)
        {
            if (tiles != null) SizeTiles();
        }

        private void FitGallery(object sender, SizeChangedEventArgs e)
        {
            tiles = (UniformGrid)sender;
            SizeTiles();
        }

        private void SizeTiles()
        {
            double width = tiles.ActualWidth;
            int columns = Math.Max(2, (int)((width + 10) / 178));
            tiles.Columns = columns;
            double cap = Math.Min(172, Math.Floor(RecentItemsScroll.ActualHeight / 2) - 11);
            tiles.Tag = Math.Round(Math.Max(110, Math.Min(cap, (width / columns - 10) * .74)));
        }

        private void FadePage(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsLoaded && (bool)e.NewValue && SystemParameters.ClientAreaAnimation)
                ((FrameworkElement)sender).BeginAnimation(OpacityProperty,
                    new DoubleAnimation(.6, 1, TimeSpan.FromMilliseconds(165)));
        }

        private static string LocationLabel(WallpaperRecord record)
        {
            var result = CountryCatalog.Resolve(record);
            if (record.CountryOverride != null && !string.IsNullOrWhiteSpace(record.Location))
                return record.Location;
            if (result.Place == null) return L.T("当前选择");
            if (result.Place.CountryOnly) return result.Place.Label;
            return L.T(result.Country) + " · " + result.Place.DisplayName +
                (result.Place.Landmark == null ? "" : " · " + L.T(result.Place.Landmark));
        }

        private static bool MatchesSearch(WallpaperRecord record, string query)
        {
            var pair = record.HasBilingual ? record.Bilingual : null;
            return string.Join(" ", record.Title, record.Location, record.Story, record.Note,
                pair == null || record.CustomTitle ? "" : pair.ChineseTitle + " " + pair.EnglishTitle,
                pair == null || record.CustomStory ? "" : pair.ChineseStory + " " + pair.EnglishStory,
                LocationLabel(record)).IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void MoreClick(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.Placement = PlacementMode.Bottom;
            button.ContextMenu.IsOpen = true;
        }

        private void LocateClick(object sender, RoutedEventArgs e)
        {
            if (selectedRecord == null) return;
            MapState.SelectedIndex = 0;
            mapFilter = CountryCatalog.DetectCountry(selectedRecord);
            MapNav.IsChecked = true;
            MapCountry.SelectedItem = mapFilter;
            var place = CountryCatalog.Resolve(selectedRecord).Place;
            if (place == null) return;
            Dispatcher.BeginInvoke(new Action(delegate {
                if (MapNav.IsChecked != true) return;
                magnification = 3;
                double scale = Math.Min(MapSurface.ActualWidth / 1200, MapSurface.ActualHeight / 530) * magnification;
                offset = new Vector((600 - place.Position.X) * scale, (265 - place.Position.Y) * scale);
                DrawMap();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }


        private bool? showDetails;
        private void GalleryResize(object sender, SizeChangedEventArgs e)
        {
            SearchFrame.Width = e.NewSize.Width < 940 ? 212 : 260;
            bool compact = e.NewSize.Height < 730;
            DetailPanel.Padding = compact ? new Thickness(16,10,14,9) : new Thickness(18,14,18,14);
            DetailsContent.Margin = compact ? new Thickness(0,4,5,2) : new Thickness(0,9,7,6);
            DetailsTitleText.Margin = new Thickness(1,compact ? 9 : 16,1,0);
            StoryDivider.Margin = compact ? new Thickness(0,7,0,7) : new Thickness(0,12,0,16);
            DetailsSource.Margin = new Thickness(0,compact ? 6 : 12,0,0);
            DetailLinks.Margin = compact ? new Thickness(0,6,0,4) : new Thickness(0,14,0,10);
            LayoutDetails();
        }

        private void ToggleDetails(object sender, RoutedEventArgs e)
        {
            if (visibleRecords.Count == 0) return;
            showDetails = DetailPanel.Visibility != Visibility.Visible;
            LayoutDetails();
        }

        private void LayoutDetails()
        {
            bool open = visibleRecords != null && visibleRecords.Count > 0 && (showDetails ?? (GalleryPage.ActualWidth >= 930));
            DetailPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            DetailColumn.Width = new GridLength(open ? (GalleryPage.ActualWidth < 930 ? 286 : 312) : 0);
            DetailGap.Width = new GridLength(open ? 18 : 0);
            DetailsToggle.Content = open ? L.T("收起详情") : L.T("展开详情");
            DetailsToggle.ToolTip = (open ? L.T("收起") : L.T("展开")) + L.T("详情 (Ctrl+D)");
        }

        private void GalleryKey(object sender, KeyEventArgs e)
        {
            if (!GalleryPage.IsVisible || CountryPopup.IsOpen) return;
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
            {
                SearchTextBox.Focus();
                SearchTextBox.SelectAll();
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.D) ToggleDetails(null, null);
            else if (Keyboard.Modifiers != ModifierKeys.None) return;
            else if (SearchTextBox.IsKeyboardFocusWithin)
            {
                if (e.Key != Key.Escape) return;
                SearchTextBox.Clear();
                Keyboard.ClearFocus();
            }
            else if (isSelectionMode || selectedRecord == null) return;
            else if (e.Key == Key.Left || e.Key == Key.Right) MovePhoto(e.Key == Key.Left ? -1 : 1);
            else if (e.Key == Key.Space)
            {
                var button = Keyboard.FocusedElement as Button;
                if (button != null && !(button.Tag is WallpaperRecord)) return;
                PreviewPhoto(null,null);
            }
            else return;
            e.Handled = true;
        }

        private void StepHero(object sender, RoutedEventArgs e)
        {
            MovePhoto(int.Parse((string)((Button)sender).Tag));
        }

        private void MovePhoto(int step)
        {
            if (visibleRecords.Count < 2) return;
            int i = (visibleRecords.IndexOf(selectedRecord) + step + visibleRecords.Count) % visibleRecords.Count;
            SelectRecord(visibleRecords[i]);
            var tile = RecentItemsControl.ItemContainerGenerator.ContainerFromIndex(i) as FrameworkElement;
            if (tile != null) tile.BringIntoView();
            FadeIn(HeroPhoto);
        }

        private static void FadeIn(UIElement item)
        {
            if (SystemParameters.ClientAreaAnimation)
                item.BeginAnimation(OpacityProperty, new DoubleAnimation(.72, 1, TimeSpan.FromMilliseconds(155)));
        }

        private void OpenCard(object sender, RoutedEventArgs e)
        {
            if (isSelectionMode) return;
            var target = (WallpaperRecord)((Button)sender).Tag;
            if (target != selectedRecord) SelectRecord(target);
            PreviewPhoto(sender, e);
        }

        private void CardDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (isSelectionMode || e.ChangedButton != MouseButton.Left) return;
            e.Handled = true;
            OpenCard(sender, e);
        }

        private void HeroDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2 && selectedRecord != null) PreviewPhoto(sender,e);
        }

        private void PreviewPhoto(object sender, RoutedEventArgs e)
        {
            PreviewImage(HeroWallpaperImage.ImageSource, true);
        }

        private void PreviewImage(ImageSource photo, bool gallery = false)
        {
            if (photo == null) { ShowStatus(L.T("未找到原图")); return; }
            var view = CreateViewer(photo, gallery);
            view.Owner = this;
            view.ShowDialog();
        }

        private Window CreateViewer(ImageSource photo, bool gallery)
        {
            var view = new Window {
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
                Background = Brushes.Black, ShowInTaskbar = false,
                WindowState = WindowState.Maximized, Title = L.T("壁纸预览")
            };
            var root = new Grid { ClipToBounds = true, Background = Brushes.Black };
            var picture = new Image { Source = photo, Stretch = Stretch.Uniform,
                RenderTransformOrigin = new Point(.5,.5) };
            RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
            var scale = new ScaleTransform();
            var shift = new TranslateTransform();
            var transforms = new TransformGroup();
            transforms.Children.Add(scale);
            transforms.Children.Add(shift);
            picture.RenderTransform = transforms;
            root.Children.Add(picture);
            var bar = new StackPanel { Orientation = Orientation.Horizontal };
            var panel = new Border { Background = new SolidColorBrush(Color.FromArgb(211,27,25,23)),
                CornerRadius = new CornerRadius(25), Padding = new Thickness(7),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0,0,0,28), Child = bar };
            root.Children.Add(panel);
            var label = new TextBlock { Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12,0,12,0), FontSize = 14, MaxWidth = 320, TextTrimming = TextTrimming.CharacterEllipsis };
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
            System.Action reveal = delegate {
                panel.Visibility = Visibility.Visible;
                root.Cursor = scale.ScaleX > 1 ? Cursors.Hand : Cursors.Arrow;
                timer.Stop();
                timer.Start();
            };
            timer.Tick += delegate {
                if (panel.IsMouseOver || picture.IsMouseCaptured) return;
                timer.Stop();
                panel.Visibility = Visibility.Hidden;
                root.Cursor = Cursors.None;
            };
            System.Action clamp = delegate {
                var src = picture.Source;
                if (src == null || src.Width <= 0 || src.Height <= 0) return;
                double fit = Math.Min(root.ActualWidth/src.Width,root.ActualHeight/src.Height)*scale.ScaleX;
                double dx = Math.Max(0,(src.Width*fit-root.ActualWidth)/2);
                double dy = Math.Max(0,(src.Height*fit-root.ActualHeight)/2);
                shift.X = Math.Max(-dx,Math.Min(dx,shift.X));
                shift.Y = Math.Max(-dy,Math.Min(dy,shift.Y));
            };
            bool multiple = gallery && visibleRecords.Count > 1;
            System.Action<double,Point> zoom = (value,point) => {
                value = Math.Min(8,Math.Max(1,value));
                double ratio = value/scale.ScaleX;
                shift.X = shift.X*ratio + (point.X-root.ActualWidth/2)*(1-ratio);
                shift.Y = shift.Y*ratio + (point.Y-root.ActualHeight/2)*(1-ratio);
                scale.ScaleX = scale.ScaleY = value;
                clamp();
                label.Text = (picture.Source == null ? L.T("未找到原图") : gallery ? selectedRecord.DisplayTitle : L.T("照片预览"))
                    + (multiple ? "    " + (visibleRecords.IndexOf(selectedRecord) + 1) + " / " + visibleRecords.Count : "")
                    + "    " + value.ToString("P0");
                reveal();
            };
            System.Action<int> browse = step => {
                if (!gallery || visibleRecords.Count < 2) return;
                MovePhoto(step);
                picture.Source = HeroWallpaperImage.ImageSource;
                zoom(1,new Point());
                FadeIn(picture);
            };
            System.Action<string,string,System.Action> add = (glyph,tip,action) => {
                var button = new Button { Content = glyph, ToolTip = tip, Style = (Style)FindResource("ViewerButton") };
                button.Click += delegate { action(); };
                bar.Children.Add(button);
            };

            if (multiple) add("\uE76B",L.T("上一张 (←)"),()=>browse(-1));
            bar.Children.Add(label);
            if (multiple) add("\uE76C",L.T("下一张 (→)"),()=>browse(1));
            add("\uE71F",L.T("缩小"),()=>zoom(scale.ScaleX/1.25,new Point(root.ActualWidth/2,root.ActualHeight/2)));
            add("\uE710",L.T("放大"),()=>zoom(scale.ScaleX*1.25,new Point(root.ActualWidth/2,root.ActualHeight/2)));
            add("\uE73F",L.T("适应窗口 (0)"),()=>zoom(1,new Point()));
            add("\uE711",L.T("退出预览 (Esc)"),()=>view.Close());
            Point last = new Point();
            picture.MouseLeftButtonDown += (o,e) => {
                last = e.GetPosition(root);
                if (e.ClickCount == 2) zoom(scale.ScaleX > 1 ? 1 : 2,last);
                else if (scale.ScaleX > 1) picture.CaptureMouse();
            };
            picture.MouseLeftButtonUp += delegate { picture.ReleaseMouseCapture(); };
            root.MouseMove += (o,e) => {
                reveal();
                if (!picture.IsMouseCaptured) return;
                Point next = e.GetPosition(root);
                shift.X += next.X-last.X;
                shift.Y += next.Y-last.Y;
                last = next;
                clamp();
            };
            root.MouseWheel += (o,e) => zoom(scale.ScaleX*Math.Pow(1.2,e.Delta/120.0),e.GetPosition(root));
            view.PreviewKeyDown += (o,e) => {
                if (e.Key == Key.Escape || e.Key == Key.Space) view.Close();
                else if (e.Key == Key.Left || e.Key == Key.Right) browse(e.Key == Key.Left ? -1 : 1);
                else if (e.Key == Key.D0 || e.Key == Key.NumPad0) zoom(1,new Point());
                else return;
                e.Handled = true;
            };
            view.Content = root;
            view.Closed += delegate { timer.Stop(); };
            zoom(1,new Point());
            return view;
        }
    }
}



