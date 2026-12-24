using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace WallpaperJournal
{
    public partial class JournalPrompt : Window
    {
        public JournalPrompt(string heading, string text, string action, bool destructive)
        {
            InitializeComponent();
            Title = Heading.Text = heading;
            Body.Text = text;
            ConfirmAction.Content = string.IsNullOrEmpty(action) ? L.T("知道了") : action;
            if (string.IsNullOrEmpty(action))
            {
                CancelAction.Visibility = Visibility.Collapsed;
                ConfirmAction.IsDefault = true;
                ConfirmAction.IsCancel = true;
            }
            else
            {
                Loaded += delegate { CancelAction.Focus(); };
                CancelAction.IsDefault = true;
            }
            if (destructive)
            {
                Mark.Text = "";
                Mark.Foreground = ConfirmAction.Background = new SolidColorBrush(Color.FromRgb(164,55,33));
                Plate.Background = new SolidColorBrush(Color.FromRgb(255,229,218));
            }
        }

        private void DragPrompt(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void Confirm(object sender, RoutedEventArgs e) { DialogResult = true; }

        internal static bool Ask(Window owner, string title, string text, string action, bool destructive = false)
        {
            var prompt = new JournalPrompt(title, text, action, destructive);
            if (owner != null && owner.IsVisible) prompt.Owner = owner;
            else prompt.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            return prompt.ShowDialog() == true;
        }

        internal static void Inform(Window owner, string title, string text)
        {
            Ask(owner, title, text, null);
        }
    }
}
