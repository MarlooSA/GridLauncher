using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace GridLauncher
{
    public partial class RelatedProcessPicker : Window
    {
        public string[] SelectedTargets { get; private set; } = Array.Empty<string>();

        public RelatedProcessPicker(Window owner)
        {
            InitializeComponent();
            Owner = owner;
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            Loaded += async (s, e) => RunningList.ItemsSource = await Task.Run(ProcessClosing.RunningApps);
        }

        void RunningList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            AddSelected.IsEnabled = RunningList.SelectedItems.Count > 0;
        }

        void AddSelected_Click(object sender, RoutedEventArgs e)
        {
            SelectedTargets = RunningList.SelectedItems.Cast<ProcessClosing.RunningApp>().Select(app => app.Target).ToArray();
            DialogResult = true;
        }
    }
}
