using System.Windows;
using System.Windows.Controls;

namespace DanchiManager.Views;

// 1行分の部屋カードを SlotCount 等分の枠に並べる。ColumnSpan が2以上のカードは複数枠分の幅で描く。
public sealed class SlotRowPanel : Panel
{
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
        nameof(Columns), typeof(int), typeof(SlotRowPanel),
        new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ColumnProperty = DependencyProperty.RegisterAttached(
        "Column", typeof(int), typeof(SlotRowPanel),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    public static readonly DependencyProperty ColumnSpanProperty = DependencyProperty.RegisterAttached(
        "ColumnSpan", typeof(int), typeof(SlotRowPanel),
        new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    public int Columns
    {
        get => (int)GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    public static int GetColumn(DependencyObject element) => (int)element.GetValue(ColumnProperty);
    public static void SetColumn(DependencyObject element, int value) => element.SetValue(ColumnProperty, value);

    public static int GetColumnSpan(DependencyObject element) => (int)element.GetValue(ColumnSpanProperty);
    public static void SetColumnSpan(DependencyObject element, int value) => element.SetValue(ColumnSpanProperty, value);

    int ColumnCount => Math.Max(1, Columns);

    protected override Size MeasureOverride(Size availableSize)
    {
        var columns = ColumnCount;
        var slotWidth = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width / columns;
        var height = 0d;
        foreach (UIElement child in InternalChildren)
        {
            var span = Math.Max(1, GetColumnSpan(child));
            child.Measure(new Size(slotWidth > 0 ? slotWidth * span : availableSize.Width, availableSize.Height));
            height = Math.Max(height, child.DesiredSize.Height);
        }
        var width = slotWidth > 0 ? availableSize.Width : 0;
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var slotWidth = finalSize.Width / ColumnCount;
        foreach (UIElement child in InternalChildren)
        {
            var column = Math.Max(0, GetColumn(child));
            var span = Math.Max(1, GetColumnSpan(child));
            child.Arrange(new Rect(column * slotWidth, 0, slotWidth * span, finalSize.Height));
        }
        return finalSize;
    }
}