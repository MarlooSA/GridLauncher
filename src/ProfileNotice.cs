using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace GridLauncher
{
    internal sealed class ProfileNotice : Window
    {
        readonly TextBlock message = new TextBlock();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };

        public ProfileNotice()
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            Width = 380;
            SizeToContent = SizeToContent.Height;
            SourceInitialized += (s, e) => Native.MakeOverlay(new WindowInteropHelper(this).Handle);

            message.TextAlignment = TextAlignment.Center;
            message.TextWrapping = TextWrapping.Wrap;
            message.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            message.SetResourceReference(TextBlock.FontFamilyProperty, "UiFont");
            message.SetResourceReference(TextBlock.FontSizeProperty, "UiFontSize");
            var card = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 12, 18, 12),
                Child = message,
                IsHitTestVisible = false
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
            Content = card;
            timer.Tick += (s, e) => { timer.Stop(); Hide(); };
            Closed += (s, e) => timer.Stop();
        }

        public void ShowProfile(string name)
        {
            message.FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            message.Text = Loc.T("profile_switched", name);
            var area = SystemParameters.WorkArea;
            Left = area.Left + (area.Width - Width) / 2;
            if (!IsVisible) Top = area.Bottom - 110;
            if (!IsVisible) Show();
            UpdateLayout();
            Top = area.Bottom - ActualHeight - 48;
            timer.Stop();
            timer.Start();
        }
    }
}
