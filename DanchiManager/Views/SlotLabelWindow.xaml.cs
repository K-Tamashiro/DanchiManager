using System.Windows;
using System.Windows.Input;

namespace DanchiManager.Views;

public partial class SlotLabelWindow
{
    // 1行目と2行目を改行でつないだ文字列。両方空なら空文字
    public string Value { get; private set; } = "";

    public SlotLabelWindow(string current)
    {
        InitializeComponent();
        var lines = (current ?? "").Replace("\r", "").Split('\n');
        Line1Box.Text = lines.Length > 0 ? lines[0] : "";
        Line2Box.Text = lines.Length > 1 ? lines[1] : "";
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) =>
        {
            Line1Box.Focus();
            Line1Box.SelectAll();
        };
    }

    // ENTER は次の欄へ移るだけで、OK は押さない
    void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (Keyboard.FocusedElement == Line1Box)
        {
            Line2Box.Focus();
            Line2Box.SelectAll();
        }
        else if (Keyboard.FocusedElement == Line2Box)
        {
            Line1Box.Focus();
        }
    }

    void Ok_Click(object sender, RoutedEventArgs e)
    {
        var line1 = Line1Box.Text.Trim();
        var line2 = Line2Box.Text.Trim();
        if (line1.Length == 0)
        {
            line1 = line2;
            line2 = "";
        }
        Value = line2.Length == 0 ? line1 : line1 + "\n" + line2;
        DialogResult = true;
        Close();
    }
}
