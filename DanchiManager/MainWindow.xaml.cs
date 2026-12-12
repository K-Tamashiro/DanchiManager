using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DanchiManager.ViewModels;

namespace DanchiManager;

public partial class MainWindow
{
    const int WmMouseHWheel = 0x020E;
    const double HorizontalWheelStep = 48;

    // 高さ優先。最大4階までを縦スクロールなしで収める。
    const int FloorsWithoutScroll = 4;
    // 各階の行の上下 Margin（0,1）の合計
    const double RowMargin = 2;
    const double ScrollEpsilon = 1;
    static readonly Duration ScrollDuration = new(TimeSpan.FromMilliseconds(280));

    // カルーセルボタンは部屋カードエリアにマウスがある間だけ出し、無操作が続いたら消す
    static readonly TimeSpan CarouselIdleTimeout = TimeSpan.FromSeconds(5);
    static readonly Duration CarouselFadeDuration = new(TimeSpan.FromMilliseconds(180));

    public static readonly DependencyProperty RoomRowHeightProperty = DependencyProperty.Register(
        nameof(RoomRowHeight), typeof(double), typeof(MainWindow), new PropertyMetadata(227.2));

    HwndSource? _source;
    MainViewModel? _viewModel;
    readonly DispatcherTimer _carouselIdleTimer = new() { Interval = CarouselIdleTimeout };
    bool _carouselAwake;

    public MainWindow()
    {
        InitializeComponent();
        RoomScroll.PreviewMouseWheel += OnRoomMouseWheel;
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => UpdateRoomRowHeight();
        _carouselIdleTimer.Tick += OnCarouselIdle;
        RoomArea.MouseEnter += OnRoomAreaMouseEnter;
        RoomArea.MouseLeave += OnRoomAreaMouseLeave;
        RoomArea.PreviewMouseMove += OnRoomAreaActivity;
        RoomArea.PreviewMouseDown += OnRoomAreaActivity;
        RoomArea.PreviewMouseWheel += OnRoomAreaActivity;
        SetCarouselOpacity(ScrollLeftButton, 0);
        SetCarouselOpacity(ScrollRightButton, 0);
    }

    // 部屋カード1行の高さ。文字サイズから決まる高さを上限に、4階分が縦に収まる高さまで縮める。
    public double RoomRowHeight
    {
        get => (double)GetValue(RoomRowHeightProperty);
        private set => SetValue(RoomRowHeightProperty, value);
    }

    void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel = e.NewValue as MainViewModel;
        if (_viewModel is not null)
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateRoomRowHeight();
    }

    void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.FloorRowHeight) or nameof(MainViewModel.FloorRows))
            Dispatcher.BeginInvoke(UpdateRoomRowHeight);
    }

    // 集計バナー：高さが足りないときは行の高さと文字を縮めて、下のボタンを押し出さない
    const double StatRowHeight = 30;
    const double StatRowMargin = 3;
    const double StatValueScale = 1.25;

    void OnStatsPanelSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.HeightChanged)
            Dispatcher.BeginInvoke(FitStatsRows);
    }

    void FitStatsRows()
    {
        // StackPanel は入りきらないと自分の高さが中身のままになるので、割り当てられた行の高さを使う
        var available = StatsPanel.Parent is Grid grid ? grid.RowDefinitions[Grid.GetRow(StatsPanel)].ActualHeight : StatsPanel.ActualHeight;
        if (available <= 0) return;
        var rows = FindStatRows(StatsPanel).ToList();
        if (rows.Count == 0) return;

        // 行の上下のすき間も一緒に縮める
        var fixedHeight = StatsFixedHeight();
        var margin = StatRowMargin;
        var height = (available - fixedHeight) / rows.Count - margin;
        if (height < StatRowHeight && height < 20)
        {
            margin = 1;
            height = (available - fixedHeight) / rows.Count - margin;
        }
        height = Math.Clamp(Math.Floor(height), 6, StatRowHeight);
        var scale = height / StatRowHeight;
        var baseFont = _viewModel?.UiFontSize ?? 16;
        foreach (var row in rows)
        {
            row.Height = height;
            row.Margin = new Thickness(0, 0, 0, margin);
            foreach (var box in FindChildren<Border>(row).Where(b => b.Style == FindResource("StatValueBox")))
                box.Margin = new Thickness(0, Math.Min(3, Math.Floor(height * 0.1)), 4, Math.Min(3, Math.Floor(height * 0.1)));
            foreach (var value in FindChildren<TextBlock>(row).Where(t => t.Style == FindResource("StatValueText")))
                value.FontSize = Math.Max(7, Math.Min(baseFont * StatValueScale, (height - 4) / 1.35));
            foreach (var label in FindChildren<TextBlock>(row).Where(t => t.Style == FindResource("StatLabelLight") || t.Style == FindResource("StatLabelDark") || t.Style == FindResource("StatUnitLight") || t.Style == FindResource("StatUnitDark")))
                label.FontSize = Math.Max(7, Math.Min(baseFont, (height - 2) / 1.35));
            foreach (var tile in FindChildren<Border>(row).Where(b => b.Style == FindResource("StatIconTile")))
            {
                tile.Width = Math.Max(8, Math.Min(24, height - 4));
                tile.Height = Math.Max(8, Math.Min(24, height - 4));
            }
            foreach (var icon in FindChildren<System.Windows.Shapes.Path>(row))
            {
                icon.Width = Math.Max(6, Math.Min(16, (height - 4) * 2 / 3));
                icon.Height = icon.Width;
            }
        }
    }
    double StatsFixedHeight()
    {
        var total = 0d;
        foreach (var child in StatsPanel.Children.OfType<FrameworkElement>())
        {
            if (child is StackPanel stack)
                total += stack.Margin.Top + stack.Margin.Bottom;
            else
                total += child.ActualHeight + child.Margin.Top + child.Margin.Bottom;
        }
        return total;
    }

    static IEnumerable<Border> FindStatRows(DependencyObject root)
    {
        foreach (var border in FindChildren<Border>(root))
        {
            if (border.Style == border.TryFindResource("StatRowLight") || border.Style == border.TryFindResource("StatRowDark"))
                yield return border;
        }
    }

    static IEnumerable<T> FindChildren<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in FindChildren<T>(child)) yield return nested;
        }
    }
    void OnRoomScrollSizeChanged(object sender, SizeChangedEventArgs e) => UpdateRoomRowHeight();

    void OnRoomScrollChanged(object sender, ScrollChangedEventArgs e) => UpdateCarouselButtons();

    void UpdateRoomRowHeight()
    {
        var preferred = _viewModel?.FloorRowHeight ?? 16 * 14.2;
        var viewport = RoomScroll.ViewportHeight;
        if (viewport <= 0)
        {
            RoomRowHeight = preferred;
            return;
        }
        var fitting = viewport / FloorsWithoutScroll - RowMargin;
        RoomRowHeight = Math.Max(1, Math.Min(preferred, fitting));
        UpdateCarouselButtons();
    }

    void UpdateCarouselButtons()
    {
        var canLeft = RoomScroll.HorizontalOffset > ScrollEpsilon;
        var canRight = RoomScroll.HorizontalOffset < RoomScroll.ScrollableWidth - ScrollEpsilon;
        ScrollLeftButton.Visibility = canLeft ? Visibility.Visible : Visibility.Collapsed;
        ScrollRightButton.Visibility = canRight ? Visibility.Visible : Visibility.Collapsed;
        var opacity = _carouselAwake ? 1d : 0d;
        FadeCarouselButton(ScrollLeftButton, opacity);
        FadeCarouselButton(ScrollRightButton, opacity);
    }

    void OnRoomAreaMouseEnter(object sender, MouseEventArgs e) => WakeCarousel();

    void OnRoomAreaActivity(object sender, InputEventArgs e) => WakeCarousel();

    void OnRoomAreaMouseLeave(object sender, MouseEventArgs e)
    {
        _carouselIdleTimer.Stop();
        _carouselAwake = false;
        UpdateCarouselButtons();
    }

    void OnCarouselIdle(object? sender, EventArgs e)
    {
        _carouselIdleTimer.Stop();
        _carouselAwake = false;
        UpdateCarouselButtons();
    }

    void WakeCarousel()
    {
        _carouselAwake = true;
        _carouselIdleTimer.Stop();
        _carouselIdleTimer.Start();
        UpdateCarouselButtons();
    }

    static void SetCarouselOpacity(Button button, double opacity)
    {
        button.Opacity = opacity;
        button.IsHitTestVisible = opacity > 0;
    }

    static void FadeCarouselButton(Button button, double opacity)
    {
        if (Math.Abs(button.Opacity - opacity) < 0.01 && !button.HasAnimatedProperties)
        {
            button.IsHitTestVisible = opacity > 0;
            return;
        }
        button.IsHitTestVisible = opacity > 0;
        var animation = new DoubleAnimation(opacity, CarouselFadeDuration);
        button.BeginAnimation(OpacityProperty, animation);
    }

    void OnScrollLeftClick(object sender, RoutedEventArgs e) => ScrollBySlots(-1);

    void OnScrollRightClick(object sender, RoutedEventArgs e) => ScrollBySlots(1);

    // 1回のクリックで部屋1列分だけ滑らかに動かす。
    void ScrollBySlots(int direction)
    {
        var slot = SlotWidth();
        var current = RoomScroll.HorizontalOffset;
        // 列の途中で止まっている場合は、まず進行方向の列境界に合わせる。
        var index = direction > 0
            ? Math.Floor(current / slot + 0.01) + 1
            : Math.Ceiling(current / slot - 0.01) - 1;
        var target = Math.Clamp(index * slot, 0, RoomScroll.ScrollableWidth);
        AnimateHorizontalOffset(target);
    }

    double SlotWidth()
    {
        var panel = FindSlotPanel(RoomScroll);
        if (panel is null || panel.Columns <= 0 || panel.ActualWidth <= 0)
            return 178;
        return panel.ActualWidth / panel.Columns;
    }

    static Views.SlotRowPanel? FindSlotPanel(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is Views.SlotRowPanel panel)
                return panel;
            var found = FindSlotPanel(child);
            if (found is not null)
                return found;
        }
        return null;
    }

    void AnimateHorizontalOffset(double target)
    {
        var animation = new DoubleAnimation(RoomScroll.HorizontalOffset, target, ScrollDuration)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        };
        animation.Completed += (_, _) =>
        {
            BeginAnimation(AnimatedHorizontalOffsetProperty, null);
            RoomScroll.ScrollToHorizontalOffset(target);
        };
        BeginAnimation(AnimatedHorizontalOffsetProperty, animation);
    }

    static readonly DependencyProperty AnimatedHorizontalOffsetProperty = DependencyProperty.Register(
        nameof(AnimatedHorizontalOffset), typeof(double), typeof(MainWindow),
        new PropertyMetadata(0d, OnAnimatedHorizontalOffsetChanged));

    double AnimatedHorizontalOffset => (double)GetValue(AnimatedHorizontalOffsetProperty);

    static void OnAnimatedHorizontalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MainWindow window)
            window.RoomScroll.ScrollToHorizontalOffset((double)e.NewValue);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _source = PresentationSource.FromVisual(this) as HwndSource;
        _source?.AddHook(OnWindowMessage);
    }

    protected override void OnClosed(EventArgs e)
    {
        _source?.RemoveHook(OnWindowMessage);
        _source = null;
        RoomScroll.PreviewMouseWheel -= OnRoomMouseWheel;
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _carouselIdleTimer.Stop();
        base.OnClosed(e);
    }

    void OnRoomMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Shift) == 0) return;
        ScrollRoomsHorizontally(-e.Delta);
        e.Handled = true;
    }

    nint OnWindowMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message != WmMouseHWheel || !IsEnabled || !RoomScroll.IsVisible) return nint.Zero;
        // WM_MOUSEHWHEELの座標はスクリーン座標。負座標のモニターにも対応する。
        var coordinates = lParam.ToInt64();
        var screenPoint = new Point(unchecked((short)coordinates), unchecked((short)(coordinates >> 16)));
        var point = RoomScroll.PointFromScreen(screenPoint);
        if (!new Rect(RoomScroll.RenderSize).Contains(point)) return nint.Zero;

        // サイドホイールは正が右。120未満の高精度入力も距離に反映する。
        var delta = unchecked((short)(wParam.ToInt64() >> 16));
        ScrollRoomsHorizontally(delta);
        handled = true;
        return nint.Zero;
    }

    void ScrollRoomsHorizontally(int delta)
    {
        if (RoomScroll.ScrollableWidth <= 0) return;
        BeginAnimation(AnimatedHorizontalOffsetProperty, null);
        var offset = RoomScroll.HorizontalOffset + delta / 120d * HorizontalWheelStep;
        RoomScroll.ScrollToHorizontalOffset(Math.Clamp(offset, 0, RoomScroll.ScrollableWidth));
    }
}
