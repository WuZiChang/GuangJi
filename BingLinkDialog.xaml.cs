using System;
using System.Windows;
using System.Windows.Input;

namespace WallpaperJournal
{
    public partial class BingLinkDialog : Window
    {
        public BingLinkDialog()
        {
            InitializeComponent();
            Loaded += delegate { LinkTextBox.Focus(); };
        }

        public bool ImportMode { get; private set; }
        public void ForImport()
        {
            ImportMode = true;
            Title = LinkTitle.Text = L.T("从必应链接导入");
            LinkHint.Text = L.T("粘贴必应 Spotlight 页面或必应壁纸图片直链");
            LinkConfirm.Content = L.T("导入壁纸");
        }

        public string Link { get; private set; }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try
                {
                    DragMove();
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        private void PasteButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string link = Clipboard.GetText().Trim();
                if (link.Length == 0) { ErrorText.Text = L.T("剪贴板里没有文字，请先复制必应链接。"); return; }
                LinkTextBox.Text = link;
                LinkTextBox.Focus();
                LinkTextBox.CaretIndex = link.Length;
            }
            catch (System.Runtime.InteropServices.ExternalException) { ErrorText.Text = L.T("暂时无法读取剪贴板，请稍后再试。"); }
        }

        private void LinkChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (ErrorText != null) ErrorText.Text = "";
        }

        private void ExtractButton_Click(object sender, RoutedEventArgs e)
        {
            string value = LinkTextBox.Text == null ? string.Empty : LinkTextBox.Text.Trim();
            Uri uri;

            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) ||
                uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort ||
                !(uri.Host.Equals("bing.com", StringComparison.OrdinalIgnoreCase) ||
                  uri.Host.EndsWith(".bing.com", StringComparison.OrdinalIgnoreCase)) ||
                (!ImportMode && uri.AbsolutePath.IndexOf("/spotlight", StringComparison.OrdinalIgnoreCase) < 0))
            {
                ErrorText.Text = ImportMode ? L.T("请输入有效的必应 HTTPS 链接。") : L.T("请输入有效的必应 Spotlight 页面链接。");
                return;
            }

            Link = value;
            DialogResult = true;
        }

    }
}
