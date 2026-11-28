using System.Windows;
using System.Windows.Interop;

namespace GridLauncher
{
    /// <summary>نافذة صغيرة: إدخال نص (اسم بروفايل) أو تأكيد (حذف).</summary>
    public partial class PromptDialog : Window
    {
        PromptDialog(Window owner, string message, bool input, string okText)
        {
            InitializeComponent();
            if (owner != null) Owner = owner;
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            Title = "Grid Launcher";
            MessageText.Text = message;
            OkBtn.Content = okText;
            CancelBtn.Content = Loc.T("cancel");
            if (input)
            {
                PromptInput.Visibility = Visibility.Visible;
                Loaded += (s, e) => PromptInput.Focus();
            }
            SourceInitialized += (s, e) => Native.SetDarkTitleBar(new WindowInteropHelper(this).Handle, Theme.IsDark);
        }

        void Ok_Click(object sender, RoutedEventArgs e) { DialogResult = true; }

        public static string AskText(Window owner, string title, string label)
        {
            var d = new PromptDialog(owner, label, true, Loc.T("save"));
            d.Title = title;
            return d.ShowDialog() == true ? d.PromptInput.Text.Trim() : null;
        }

        public static bool Confirm(Window owner, string message, string okText)
        {
            var d = new PromptDialog(owner, message, false, okText);
            return d.ShowDialog() == true;
        }
    }
}
