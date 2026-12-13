using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Mousquetaire.Class;

public static class ResponsiveGridViewColumns
{
    private const double MinimumColumnWidth = 56;
    private static readonly ConditionalWeakTable<ListView, double[]> OriginalWidths = new();
    private static readonly ConditionalWeakTable<ListView, SizeChangedEventHandler> ScrollViewerResizeHandlers = new();

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(ResponsiveGridViewColumns),
        new PropertyMetadata(false, OnIsEnabledChanged));

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    private static void OnIsEnabledChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is not ListView listView)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            listView.Loaded += ListView_Loaded;
            listView.SizeChanged += ListView_SizeChanged;
            ScheduleColumnResize(listView);
        }
        else
        {
            listView.Loaded -= ListView_Loaded;
            listView.SizeChanged -= ListView_SizeChanged;
            if (ScrollViewerResizeHandlers.TryGetValue(listView, out SizeChangedEventHandler? handler))
            {
                ScrollViewer? scrollViewer = FindVisualChild<ScrollViewer>(listView);
                if (scrollViewer is not null)
                {
                    scrollViewer.SizeChanged -= handler;
                }

                ScrollViewerResizeHandlers.Remove(listView);
            }

            OriginalWidths.Remove(listView);
        }
    }

    private static void ListView_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is ListView listView)
        {
            AttachScrollViewerResizeHandler(listView);
            ScheduleColumnResize(listView);
        }
    }

    private static void ListView_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is ListView listView)
        {
            ScheduleColumnResize(listView);
        }
    }

    private static void AttachScrollViewerResizeHandler(ListView listView)
    {
        if (ScrollViewerResizeHandlers.TryGetValue(listView, out _))
        {
            return;
        }

        ScrollViewer? scrollViewer = FindVisualChild<ScrollViewer>(listView);
        if (scrollViewer is null)
        {
            return;
        }

        SizeChangedEventHandler handler = (_, _) => ScheduleColumnResize(listView);
        scrollViewer.SizeChanged += handler;
        ScrollViewerResizeHandlers.Add(listView, handler);
    }

    private static void ScheduleColumnResize(ListView listView)
    {
        listView.Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() => ResizeColumns(listView)));
    }

    private static void ResizeColumns(ListView listView)
    {
        if (listView.View is not GridView gridView || gridView.Columns.Count == 0)
        {
            return;
        }

        double[] originalWidths = OriginalWidths.GetValue(
            listView,
            _ => gridView.Columns.Select(column => column.Width).ToArray());
        if (originalWidths.Length != gridView.Columns.Count)
        {
            OriginalWidths.Remove(listView);
            originalWidths = OriginalWidths.GetValue(
                listView,
                _ => gridView.Columns.Select(column => column.Width).ToArray());
        }

        ScrollViewer? scrollViewer = FindVisualChild<ScrollViewer>(listView);
        double availableWidth = scrollViewer?.ViewportWidth ?? listView.ActualWidth;
        if (double.IsNaN(availableWidth) || double.IsInfinity(availableWidth) || availableWidth <= 0)
        {
            return;
        }

        double totalWidth = originalWidths.Sum();
        if (totalWidth <= 0 || originalWidths.Any(width => !double.IsFinite(width) || width < 0))
        {
            return;
        }

        if (totalWidth <= availableWidth)
        {
            double stretchRatio = availableWidth / totalWidth;
            for (int index = 0; index < gridView.Columns.Count; index++)
            {
                gridView.Columns[index].Width = originalWidths[index] * stretchRatio;
            }

            return;
        }

        double[] minimumWidths = originalWidths
            .Select(width => Math.Min(width, MinimumColumnWidth))
            .ToArray();
        double totalMinimumWidth = minimumWidths.Sum();
        double totalShrinkableWidth = totalWidth - totalMinimumWidth;
        if (totalShrinkableWidth <= 0)
        {
            return;
        }

        double shrinkRatio = Math.Clamp((totalWidth - availableWidth) / totalShrinkableWidth, 0, 1);
        for (int index = 0; index < gridView.Columns.Count; index++)
        {
            gridView.Columns[index].Width = originalWidths[index]
                - ((originalWidths[index] - minimumWidths[index]) * shrinkRatio);
        }
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is T result)
            {
                return result;
            }

            T? descendant = FindVisualChild<T>(child);
            if (descendant is not null)
            {
                return descendant;
            }
        }

        return null;
    }
}
