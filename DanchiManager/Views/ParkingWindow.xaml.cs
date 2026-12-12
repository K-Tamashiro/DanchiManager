using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DanchiManager.Models;

namespace DanchiManager.Views;

public partial class ParkingWindow
{
    const string DateError = "日付は yyyy/MM/dd の形で入力してください（例 2026/04/01）。";

    public ParkingWindow()
    {
        InitializeComponent();
        DialogHook.Attach(this);
        PreviewKeyDown += OnPreviewKeyDown;
    }

    // ENTER は次の入力欄へ移るだけにする。コンボボックスの一覧を開いているときは選択に使う
    void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (Keyboard.FocusedElement is ComboBox { IsDropDownOpen: true }) return;
        if (Keyboard.FocusedElement is not (TextBox or ComboBox)) return;
        e.Handled = true;
        var focused = (UIElement)Keyboard.FocusedElement;
        // 利用開始日が正しくなければ、ここに留めて知らせる
        if (focused is TextBox box && IsStartDateBox(box) && !NormalizeStartDate(box)) return;
        focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
    }

    void StartDate_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is not TextBox box) return;
        // 入力し直せるよう、正しくなるまでこの欄に戻す
        if (!NormalizeStartDate(box))
            Dispatcher.BeginInvoke(() => { if (box.IsVisible && box.IsEnabled) box.Focus(); });
    }

    static bool IsStartDateBox(TextBox box) =>
        box.DataContext is ParkingSlot && box.GetBindingExpression(TextBox.TextProperty)?.ResolvedSourcePropertyName == nameof(ParkingSlot.StartDate);

    static bool NormalizeStartDate(TextBox box)
    {
        if (ParkingSlot.TryNormalizeDate(box.Text, out var normalized))
        {
            if (box.Text != normalized) box.Text = normalized;
            box.ClearValue(ToolTipProperty);
            return true;
        }
        box.ToolTip = DateError;
        box.SelectAll();
        var tip = new ToolTip { Content = DateError, PlacementTarget = box, Placement = PlacementMode.Bottom, IsOpen = true };
        box.ToolTip = tip;
        return false;
    }

    void CalendarButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.DataContext is not ParkingSlot slot) return;
        var calendar = new Calendar { SelectionMode = CalendarSelectionMode.SingleDate };
        if (ParkingSlot.TryNormalizeDate(slot.StartDate, out var current) && current.Length > 0)
        {
            var date = DateTime.ParseExact(current, "yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
            calendar.SelectedDate = date;
            calendar.DisplayDate = date;
        }
        var popup = new Popup
        {
            Child = calendar,
            PlacementTarget = button,
            Placement = PlacementMode.Bottom,
            StaysOpen = false,
            AllowsTransparency = true,
        };
        calendar.SelectedDatesChanged += (_, _) =>
        {
            if (calendar.SelectedDate is { } picked)
                slot.StartDate = picked.ToString("yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
            popup.IsOpen = false;
        };
        popup.IsOpen = true;
    }
}
