using System.Windows.Controls;
using System.Windows.Input;

namespace DanchiManager.Views;

public partial class DatabaseLocationWindow
{
    public DatabaseLocationWindow()
    {
        InitializeComponent();
        DialogHook.Attach(this);
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) =>
        {
            LocationBox.Focus();
            LocationBox.SelectAll();
        };
    }

    // ENTER は決定せず、TAB と同じく次の項目へ移る
    static void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.FocusedElement is not TextBox box) return;
        e.Handled = true;
        box.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
    }
}