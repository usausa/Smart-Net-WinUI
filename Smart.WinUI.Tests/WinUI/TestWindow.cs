namespace Smart.WinUI;

using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;

using Windows.Graphics;

internal sealed class TestWindow : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly AppWindow window = AppWindow.Create();

    private readonly DesktopWindowXamlSource source = new();

    public TestWindow(FrameworkElement content)
    {
        window.IsShownInSwitchers = false;
        window.MoveAndResize(new RectInt32(-20000, 0, 400, 300));

        var hwnd = Win32Interop.GetWindowFromWindowId(window.Id);
        var style = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.ExtendedStyle);
        _ = NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.ExtendedStyle, style | NativeMethods.NoActivateStyle);

        var loaded = false;
        content.Loaded += (_, _) => loaded = true;
        source.Initialize(window.Id);
        source.Content = content;
        window.Show(false);
        XamlThread.ProcessUntil(() => loaded, Timeout);
    }

    public void Dispose()
    {
        source.Dispose();
        window.Destroy();
    }
}
