namespace Smart.WinUI.Validation;

using System.Reflection;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Xaml.Interactivity;

using Smart.Mvvm.ViewModels;
using Smart.WinUI.Messaging;

public sealed class ValidationFocusBehaviorTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static readonly MethodInfo LoadedMethod =
        typeof(ValidationFocusBehavior).GetMethod("OnLoaded", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static readonly MethodInfo UnloadedMethod =
        typeof(ValidationFocusBehavior).GetMethod("OnUnloaded", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static readonly PropertyInfo ReferenceCountProperty =
        typeof(ValidationFocusRequest).GetProperty("ReferenceCount", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private sealed class TestViewModel : ViewModelBase;

    private static ValidationFocusBehavior Attach(ValidationFocusRequest request)
    {
        var behavior = new ValidationFocusBehavior { Request = request };
        Interaction.GetBehaviors(new Border()).Add(behavior);
        return behavior;
    }

    private static void RaiseLoaded(ValidationFocusBehavior behavior) => LoadedMethod.Invoke(behavior, [behavior.AssociatedObject, null]);

    private static void RaiseUnloaded(ValidationFocusBehavior behavior) => UnloadedMethod.Invoke(behavior, [behavior.AssociatedObject, null]);

    private static int GetReferenceCount(ValidationFocusRequest request) => (int)ReferenceCountProperty.GetValue(request)!;

    private static TextBox Keyed(string key)
    {
        var textBox = new TextBox();
        Smart.WinUI.Behavior.SetKey(textBox, key);
        return textBox;
    }

    [Fact]
    public void FindTargetReturnsFirstElementWithError()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var second = Keyed("Second");
            var root = new StackPanel { Children = { Keyed("First"), new Border { Child = second }, Keyed("Third") } };
            using var errors = new ErrorInfo();
            errors.AddError("Second", "error");
            errors.AddError("Third", "error");

            // Act
            var target = ValidationFocusBehavior.FindTarget(root, errors);

            // Assert
            Assert.Same(second, target);
        });
    }

    [Fact]
    public void FindTargetSkipsDisabledAndCollapsedElements()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var disabled = Keyed("A");
            disabled.IsEnabled = false;
            var collapsed = Keyed("B");
            collapsed.Visibility = Visibility.Collapsed;
            var enabled = Keyed("D");
            var root = new StackPanel { Children = { disabled, collapsed, new Border { Visibility = Visibility.Collapsed, Child = Keyed("C") }, enabled } };
            using var errors = new ErrorInfo();
            foreach (var key in (string[])["A", "B", "C", "D"])
            {
                errors.AddError(key, "error");
            }

            // Act
            var target = ValidationFocusBehavior.FindTarget(root, errors);

            // Assert
            Assert.Same(enabled, target);
        });
    }

    [Fact]
    public void FindTargetReturnsNullWithoutError()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var root = new StackPanel { Children = { Keyed("First") } };
            using var errors = new ErrorInfo();

            // Act
            var target = ValidationFocusBehavior.FindTarget(root, errors);

            // Assert
            Assert.Null(target);
        });
    }

    [Fact]
    public void FocusesElementInsideScrollViewerShownAfterRequest()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var button = new Button();
            Smart.WinUI.Behavior.SetKey(button, "First");
            var viewer = new ScrollViewer { Visibility = Visibility.Collapsed, Content = button };
            var panel = new StackPanel { Children = { new Button(), viewer } };
            using var errors = new ErrorInfo();
            errors.AddError("First", "error");
            var request = new ValidationFocusRequest();
            Interaction.GetBehaviors(panel).Add(new ValidationFocusBehavior { Request = request, Target = errors });
            using var window = new TestWindow(panel);

            // Act
            request.FocusRequest();
            viewer.Visibility = Visibility.Visible;
            XamlThread.ProcessUntil(() => button.FocusState != FocusState.Unfocused, Timeout);

            // Assert
            Assert.NotEqual(FocusState.Unfocused, button.FocusState);
        });
    }

    [Fact]
    public void FocusesElementWithErrorOfViewModel()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            using var viewModel = new TestViewModel();
            viewModel.Errors.AddError("First", "error");
            var button = new Button();
            Smart.WinUI.Behavior.SetKey(button, "First");
            var panel = new StackPanel { DataContext = viewModel, Children = { new Button(), button } };
            var request = new ValidationFocusRequest();
            Interaction.GetBehaviors(panel).Add(new ValidationFocusBehavior { Request = request });
            using var window = new TestWindow(panel);

            // Act
            request.FocusRequest();
            XamlThread.ProcessUntil(() => button.FocusState != FocusState.Unfocused, Timeout);

            // Assert
            Assert.NotEqual(FocusState.Unfocused, button.FocusState);
        });
    }

    [Fact]
    public void SubscribesRequestWhenLoaded()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new ValidationFocusRequest();
            var behavior = Attach(request);
            var before = GetReferenceCount(request);

            // Act
            RaiseLoaded(behavior);

            // Assert
            Assert.Equal(0, before);
            Assert.Equal(1, GetReferenceCount(request));
        });
    }

    [Fact]
    public void UnsubscribesRequestWhenUnloaded()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new ValidationFocusRequest();
            var behavior = Attach(request);
            RaiseLoaded(behavior);

            // Act
            RaiseUnloaded(behavior);

            // Assert
            Assert.Equal(0, GetReferenceCount(request));
        });
    }

    [Fact]
    public void SubscribesRequestAgainWhenReloaded()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new ValidationFocusRequest();
            var behavior = Attach(request);
            RaiseLoaded(behavior);
            RaiseUnloaded(behavior);

            // Act
            RaiseLoaded(behavior);

            // Assert
            Assert.Equal(1, GetReferenceCount(request));
        });
    }

    [Fact]
    public void FollowsRequestChangedWhileLoaded()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var first = new ValidationFocusRequest();
            var second = new ValidationFocusRequest();
            var behavior = Attach(first);
            RaiseLoaded(behavior);

            // Act
            behavior.Request = second;

            // Assert
            Assert.Equal(0, GetReferenceCount(first));
            Assert.Equal(1, GetReferenceCount(second));
        });
    }

    [Fact]
    public void UnsubscribesRequestWhenDetached()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new ValidationFocusRequest();
            var behavior = Attach(request);
            RaiseLoaded(behavior);

            // Act
            behavior.Detach();

            // Assert
            Assert.Equal(0, GetReferenceCount(request));
        });
    }
}
