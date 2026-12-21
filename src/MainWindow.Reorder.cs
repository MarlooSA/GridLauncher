using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GridLauncher
{
    public partial class MainWindow
    {
        readonly Dictionary<ListBoxItem, TranslateTransform> dragOffsets = new Dictionary<ListBoxItem, TranslateTransform>();
        FrameworkElement pressedGrip;
        Point gripStart, dragPointer;
        Profile reorderProfile;
        AppItem draggedApp;
        ScrollViewer dragScroll;
        int dropIndex = -1;

        void Grip_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            pressedGrip = (FrameworkElement)sender;
            gripStart = e.GetPosition(AppsList);
        }

        void Grip_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || !ReferenceEquals(sender, pressedGrip) ||
                draggedApp != null || pressedGrip.DataContext is not AppItem app) return;
            var position = e.GetPosition(AppsList);
            if (Math.Abs(position.X - gripStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(position.Y - gripStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;

            var grip = pressedGrip;
            pressedGrip = null;
            draggedApp = app;
            reorderProfile = active;
            dropIndex = -1;
            dragScroll = FindScrollViewer(AppsList);
            var scrollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
            scrollTimer.Tick += ScrollWhileDragging;
            scrollTimer.Start();
            try
            {
                if (DragDrop.DoDragDrop(grip, new DataObject(typeof(AppItem), app), DragDropEffects.Move) == DragDropEffects.Move &&
                    reorderProfile == active && dropIndex >= 0)
                {
                    var apps = active.Apps;
                    int from = apps.IndexOf(app);
                    ResetDragOffsets();
                    if (from >= 0 && from != dropIndex) apps.Move(from, dropIndex);
                }
            }
            finally
            {
                scrollTimer.Stop();
                ResetDragOffsets();
                draggedApp = null;
                reorderProfile = null;
                dragScroll = null;
                dropIndex = -1;
            }
        }

        void AppsList_DragOver(object sender, DragEventArgs e)
        {
            if (!IsReorder(e)) return;
            dragPointer = e.GetPosition(AppsList);
            UpdateDragPreview();
            e.Effects = dropIndex >= 0 ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        }

        void AppsList_Drop(object sender, DragEventArgs e)
        {
            if (!IsReorder(e)) return;
            dragPointer = e.GetPosition(AppsList);
            UpdateDragPreview();
            e.Effects = dropIndex >= 0 ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        }

        void AppsList_DragLeave(object sender, DragEventArgs e)
        {
            if (!IsReorder(e) || InsideList(e.GetPosition(AppsList))) return;
            dropIndex = -1;
            ResetDragOffsets();
        }

        bool IsReorder(DragEventArgs e) =>
            draggedApp != null && active == reorderProfile && e.Data.GetDataPresent(typeof(AppItem));

        bool InsideList(Point p) =>
            p.X >= 0 && p.X < AppsList.ActualWidth && p.Y >= 0 && p.Y < AppsList.ActualHeight;

        void ScrollWhileDragging(object sender, EventArgs e)
        {
            if (dropIndex < 0 || dragScroll == null) return;
            double offset = dragScroll.VerticalOffset;
            if (dragPointer.Y < 28) dragScroll.LineUp();
            else if (dragPointer.Y > AppsList.ActualHeight - 28) dragScroll.LineDown();
            else return;
            AppsList.UpdateLayout();
            if (offset != dragScroll.VerticalOffset) UpdateDragPreview();
        }

        void UpdateDragPreview()
        {
            if (active != reorderProfile || !InsideList(dragPointer))
            {
                dropIndex = -1;
                ResetDragOffsets();
                return;
            }

            int from = active.Apps.IndexOf(draggedApp);
            var rows = new List<(int Index, ListBoxItem Row)>();
            for (int i = 0; i < AppsList.Items.Count; i++)
                if (AppsList.ItemContainerGenerator.ContainerFromIndex(i) is ListBoxItem row)
                    rows.Add((i, row));

            if (from < 0 || rows.Count == 0) { dropIndex = -1; return; }
            var first = rows[0];
            double stride = first.Row.ActualHeight + first.Row.Margin.Top + first.Row.Margin.Bottom;
            if (stride <= 0) { dropIndex = -1; return; }
            dragOffsets.TryGetValue(first.Row, out var firstOffset);
            double top = first.Row.TranslatePoint(new Point(), AppsList).Y - (firstOffset?.Y ?? 0);
            int slot = first.Index + (int)Math.Floor((dragPointer.Y - top) / stride);
            dropIndex = Math.Clamp(slot, 0, active.Apps.Count - 1);

            foreach (var (index, row) in rows)
            {
                int shift = 0;
                if (index == from) shift = dropIndex - from;
                else if (index > from && index <= dropIndex) shift = -1;
                else if (index < from && index >= dropIndex) shift = 1;
                row.Opacity = index == from ? 0.38 : 1;
                if (!dragOffsets.TryGetValue(row, out var offset))
                {
                    offset = new TranslateTransform();
                    row.RenderTransform = offset;
                    dragOffsets.Add(row, offset);
                }
                double destination = stride * shift;
                if ((double)offset.GetAnimationBaseValue(TranslateTransform.YProperty) == destination) continue;
                double current = offset.Y;
                offset.Y = destination;
                offset.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(current, destination,
                    TimeSpan.FromMilliseconds(140))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.Stop
                });
            }
        }

        void ResetDragOffsets()
        {
            foreach (var (row, offset) in dragOffsets)
            {
                offset.BeginAnimation(TranslateTransform.YProperty, null);
                row.ClearValue(RenderTransformProperty);
                row.ClearValue(OpacityProperty);
            }
            dragOffsets.Clear();
        }

        static ScrollViewer FindScrollViewer(DependencyObject parent)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                var scroll = child as ScrollViewer ?? FindScrollViewer(child);
                if (scroll != null) return scroll;
            }
            return null;
        }
    }
}
