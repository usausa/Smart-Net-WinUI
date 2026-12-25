namespace Smart.WinUI.Interactivity;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

public sealed class SetFocusActionTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static void ProcessUntilFocused(Control control) =>
        XamlThread.ProcessUntil(() => control.FocusState != FocusState.Unfocused, Timeout);

    [Fact]
    public void FocusesSender()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var button = new Button();
            using var window = new TestWindow(new StackPanel { Children = { new Button(), button } });
            var action = new SetFocusAction();

            // Act
            var result = action.Execute(button, null);

            // Assert
            Assert.True((bool)result);
            Assert.NotEqual(FocusState.Unfocused, button.FocusState);
        });
    }

    [Fact]
    public void FocusesTargetObject()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var button = new Button();
            var panel = new StackPanel { Children = { new Button(), button } };
            using var window = new TestWindow(panel);
            var action = new SetFocusAction { TargetObject = button };

            // Act
            var result = action.Execute(panel, null);

            // Assert
            Assert.True((bool)result);
            Assert.NotEqual(FocusState.Unfocused, button.FocusState);
        });
    }

    [Fact]
    public void FocusesElementShownAfterExecute()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var button = new Button { Visibility = Visibility.Collapsed };
            using var window = new TestWindow(new StackPanel { Children = { new Button(), button } });
            var action = new SetFocusAction { TargetObject = button };

            // Act
            action.Execute(null, null);
            button.Visibility = Visibility.Visible;
            ProcessUntilFocused(button);

            // Assert
            Assert.NotEqual(FocusState.Unfocused, button.FocusState);
        });
    }

    [Fact]
    public void FocusesElementEnabledAfterExecute()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var button = new Button { IsEnabled = false };
            using var window = new TestWindow(new StackPanel { Children = { new Button(), button } });
            var action = new SetFocusAction { TargetObject = button };

            // Act
            action.Execute(null, null);
            button.IsEnabled = true;
            ProcessUntilFocused(button);

            // Assert
            Assert.NotEqual(FocusState.Unfocused, button.FocusState);
        });
    }

    [Fact]
    public void FocusesElementInsideScrollViewerShownAfterExecute()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var button = new Button();
            var viewer = new ScrollViewer { Visibility = Visibility.Collapsed, Content = button };
            using var window = new TestWindow(new StackPanel { Children = { new Button(), viewer } });
            var action = new SetFocusAction { TargetObject = button };

            // Act
            action.Execute(null, null);
            viewer.Visibility = Visibility.Visible;
            ProcessUntilFocused(button);

            // Assert
            Assert.NotEqual(FocusState.Unfocused, button.FocusState);
        });
    }
}
