namespace Smart.WinUI.Interactivity;

using Microsoft.UI.Xaml;
using Microsoft.Xaml.Interactivity;

public sealed class SetFocusAction : DependencyObject, IAction
{
    public static readonly DependencyProperty TargetObjectProperty = DependencyProperty.Register(
        nameof(TargetObject),
        typeof(FrameworkElement),
        typeof(SetFocusAction),
        new PropertyMetadata(null));

    public FrameworkElement? TargetObject
    {
        get => (FrameworkElement?)GetValue(TargetObjectProperty);
        set => SetValue(TargetObjectProperty, value);
    }

    public object Execute(object? sender, object? parameter)
    {
        var element = TargetObject ?? (sender as FrameworkElement);
        if (element is null)
        {
            return false;
        }

        if (element.Focus(FocusState.Programmatic))
        {
            return true;
        }

        PostFocus(element);
        return false;
    }

    private static void PostFocus(FrameworkElement element) =>
        element.DispatcherQueue.TryEnqueue(() =>
        {
            element.UpdateLayout();
            element.Focus(FocusState.Programmatic);
        });
}
