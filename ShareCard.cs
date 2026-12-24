using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using WallpaperJournal.Models;

namespace WallpaperJournal
{
    public partial class MainWindow
    {
        private void OpenShareCard(object sender, RoutedEventArgs e)
        {
            if (Busy() || travelItem == null || !travelItem.HasVisit) return;
            DateTime visit;
            string issue = ThenPhoto.Source == null ? L.T("无法打开原壁纸，请先检查资料库。") :
                NowPhoto.Source == null ? L.T("请先在「编辑打卡」中添加实拍照片，或选择一张能正常打开的实拍照。") : null;
            if (issue != null) { JournalPrompt.Inform(this, L.T("分享卡片"), issue); return; }
            if (!DateTime.TryParseExact(travelItem.Trip.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out visit))
            {
                JournalPrompt.Inform(this, L.T("分享卡片"), L.T("请在「编辑打卡」中检查到访日期。"));
                return;
            }
            var card = new ShareCard(travelItem, visit, ThenPhoto.Source, NowPhoto.Source) { Owner = this };
            if (card.ShowDialog() == true) ShowStatus(L.T("分享卡片已保存"));
        }
    }

    public partial class ShareCard : Window
    {
        private readonly DateTime saved, visited;
        private readonly ImageSource wallpaper, photo;
        private readonly BitmapImage logo = new BitmapImage(new Uri("pack://application:,,,/AppIcon-preview.png"));
        private bool ready, fits;
        private int rotation;
        private ImageSource framedPhoto;

        private void RotateShot(object sender, RoutedEventArgs e)
        {
            rotation = (rotation + 90) % 360;
            framedPhoto = rotation == 0 ? photo : new TransformedBitmap((BitmapSource)photo, new RotateTransform(rotation));
            Second.Value = .5;
            Refresh(null,null);
        }
        private static readonly Brush Paper = Brushes.FloralWhite;
        private static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(52,36,24));
        private static readonly Brush Rust = new SolidColorBrush(Color.FromRgb(167,71,24));

        public ShareCard(WallpaperRecord item, DateTime visit, ImageSource before, ImageSource after)
        {
            InitializeComponent();
            Height = Math.Min(Height, Math.Max(MinHeight, SystemParameters.WorkArea.Height - 32));
            Width = Math.Min(Width, Math.Max(MinWidth, SystemParameters.WorkArea.Width - 40));
            saved = item.CapturedAt.Date;
            visited = visit.Date;
            wallpaper = before;
            framedPhoto = photo = after;
            Place.Text = item.Trip.Place ?? "";
            var story = (item.Trip.Story ?? "").Trim();
            int end = story.IndexOfAny(new[]{'。','！','？','\r','\n','!','?'});
            int stop = story.IndexOf(". ", StringComparison.Ordinal);
            if (stop >= 0 && (end < 0 || stop < end)) end = stop;
            if (end >= 0) story = story.Substring(0, end+1).Trim();
            Note.Text = story.Length == 0 && visited >= saved ? L.T("我走进了曾经的壁纸。") : story;
            ready = true;
            Refresh(null,null);
        }

        private static FormattedText Type(string text, double size, Brush color, bool serif, bool bold)
        {
            var face = new Typeface(new FontFamily(serif ? "Georgia, SimSun" : "Segoe UI, Microsoft YaHei UI"),
                FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
            return new FormattedText(text, CultureInfo.GetCultureInfo(L.IsEnglish ? "en-US" : "zh-CN"),
                FlowDirection.LeftToRight, face, size, color, 2.0);
        }

        private void Text(DrawingContext dc, string value, double x, double y, double width, double size,
            Brush brush, bool serif = false, bool bold = false, bool right = false, int lines = 1)
        {
            if (String.IsNullOrWhiteSpace(value)) return;
            FormattedText t;
            double min = Math.Min(size, 19);
            do {
                t = Type(value, size, brush, serif, bold);
                t.Trimming = TextTrimming.None;
                t.MaxTextWidth = width;
                t.LineHeight = size * 1.33;
                if (t.Height <= t.LineHeight * lines + .5) break;
                size -= 1;
            } while (size >= min);
            if (t.Height > t.LineHeight * lines + .5) fits = false;
            t.MaxLineCount = lines;
            t.Trimming = TextTrimming.CharacterEllipsis;
            t.TextAlignment = right ? TextAlignment.Right : TextAlignment.Left;
            if (lines > 1) y += (90 - t.Height) / 2;
            dc.DrawText(t, new Point(x,y));
        }

        private void Photo(DrawingContext dc, ImageSource source, double y, double offset, string label, DateTime date)
        {
            const double h = 345;
            double scale = Math.Max(720/source.Width, h/source.Height);
            double w = source.Width*scale, height = source.Height*scale;
            dc.PushClip(new RectangleGeometry(new Rect(0,y,720,h)));
            dc.DrawImage(source,new Rect((720-w)*offset,y+(h-height)*offset,w,height));
            var shade = new LinearGradientBrush(Colors.Transparent,Color.FromArgb(181,20,14,10),90);
            dc.DrawRectangle(shade,null,new Rect(0,y+h-115,720,115));
            Text(dc,label,34,y+h-55,310,20,Brushes.White,false,true);
            if (Dates.IsChecked == true)
                Text(dc,date.ToString("yyyy  /  MM  /  dd",CultureInfo.InvariantCulture),360,y+h-55,326,20,Brushes.White,false,false,true);
            dc.Pop();
        }

        private void Refresh(object sender, RoutedEventArgs e)
        {
            if (!ready) return;
            fits = true;
            var art = new DrawingGroup();
            RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
            using (var dc = art.Open())
            {
                dc.DrawRectangle(Paper,null,new Rect(0,0,720,960));
                Photo(dc,wallpaper,0,First.Value,L.T("收藏的壁纸"),saved);
                Photo(dc,framedPhoto,351,Second.Value,L.T("到访实拍"),visited);
                int days = (visited-saved).Days;
                string title = Place.Text.Trim();
                if (title.Length == 0) title = L.T("从壁纸到现实");
                else Text(dc,L.T("从壁纸到现实"),34,724,400,21,Rust,false,true);
                Text(dc,title,32,Place.Text.Trim().Length == 0 ? 750 : 760,days > 999 ? 410 : 450,41,Ink,true,true);
                if (days > 0)
                {
                    string unit = L.IsEnglish ? (days == 1 ? "day later" : "days later") : "天后";
                    double unitWidth = L.IsEnglish ? (days == 1 ? 86 : 96) : 48;
                    Text(dc,days.ToString(CultureInfo.InvariantCulture),days > 999 ? 445 : 488,748,(days > 999 ? 235 : 192)-unitWidth,54,Rust,true,false,true);
                    Text(dc,unit,690-unitWidth,784,unitWidth,19,Rust,false,true);
                }
                else Text(dc,days == 0 ? L.T("当天抵达") : L.T("旧地重逢"),495,777,190,24,Rust,true,true,true);
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(218,202,182)),null,new Rect(34,833,652,1));
                Text(dc,Note.Text.Trim(),34,849,494,22,Ink,false,false,false,3);
                dc.DrawImage(logo,new Rect(557,878,32,32));
                Text(dc,L.IsEnglish ? "GuangJi" : "光 迹",597,880,98,21,Ink,false,true);
            }
            art.Freeze();
            Preview.Source = new DrawingImage(art);
            Export.IsEnabled = fits;
            Warning.Visibility = fits ? Visibility.Collapsed : Visibility.Visible;
        }

        internal void Encode(Stream stream)
        {
            if (!fits) throw new InvalidOperationException();
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) dc.DrawDrawing(((DrawingImage)Preview.Source).Drawing);
            var bitmap = new RenderTargetBitmap(1440,1920,192,192,PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            encoder.Save(stream);
        }

        private void SaveCard(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog { Filter="PNG (*.png)|*.png", DefaultExt=".png",
                FileName="GuangJi-"+DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)+".png" };
            dialog.FileOk += delegate(object source, System.ComponentModel.CancelEventArgs args)
            {
                string path = dialog.FileName;
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith(System.IO.Path.GetFullPath(Services.AppStorage.ImagesDirectory).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    args.Cancel = true;
                    MessageBox.Show(L.T("请选择资料库图片目录以外的位置，保存为 PNG 文件。"), Title);
                }
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                using (var data = new MemoryStream())
                {
                    Encode(data);
                    File.WriteAllBytes(dialog.FileName,data.ToArray());
                }
            }
            catch (Exception)
            {
                JournalPrompt.Inform(this, L.T("分享卡片"), L.T("图片保存失败，请检查保存位置和可用空间。"));
                return;
            }
            DialogResult = true;
        }
    }
}
