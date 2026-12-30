namespace Smart.WinUI.Interactivity;

using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;

using Smart.WinUI.Input;

public sealed class HyperlinkCommandTests
{
    private static Hyperlink CreateHyperlink() => new() { Inlines = { new Run { Text = "link" } } };

    private static void Click(TextBlock textBlock)
    {
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(textBlock).GetChildren().Single();
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
        XamlThread.ProcessUntil(static () => false, TimeSpan.FromMilliseconds(50));
    }

    [Fact]
    public void ExecutesCommandWhenClicked()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var received = new List<object?>();
            var hyperlink = CreateHyperlink();
            HyperlinkCommand.SetCommand(hyperlink, new DelegateCommand<object?>(received.Add));
            HyperlinkCommand.SetCommandParameter(hyperlink, "parameter");
            var textBlock = new TextBlock { Inlines = { hyperlink } };
            using var window = new TestWindow(textBlock);

            // Act
            Click(textBlock);

            // Assert
            Assert.Equal(["parameter"], received);
        });
    }

    [Fact]
    public void ExecutesOnlyCurrentCommandWhenCommandChanged()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var old = 0;
            var current = 0;
            var hyperlink = CreateHyperlink();
            HyperlinkCommand.SetCommand(hyperlink, new DelegateCommand(() => old++));
            HyperlinkCommand.SetCommand(hyperlink, new DelegateCommand(() => current++));
            var textBlock = new TextBlock { Inlines = { hyperlink } };
            using var window = new TestWindow(textBlock);

            // Act
            Click(textBlock);

            // Assert
            Assert.Equal(0, old);
            Assert.Equal(1, current);
        });
    }

    [Fact]
    public void IgnoresWhenCommandCanNotExecute()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var count = 0;
            var hyperlink = CreateHyperlink();
            HyperlinkCommand.SetCommand(hyperlink, new DelegateCommand(() => count++, static () => false));
            var textBlock = new TextBlock { Inlines = { hyperlink } };
            using var window = new TestWindow(textBlock);

            // Act
            Click(textBlock);

            // Assert
            Assert.Equal(0, count);
        });
    }
}
