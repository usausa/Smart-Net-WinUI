namespace Smart.WinUI.Interactivity;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.Xaml.Interactivity;

[TypeConstraint(typeof(TextBox))]
public sealed class SelectAllTextOnFocusBehavior : Behavior<TextBox>
{
    private bool suspended;

    protected override void OnAttached()
    {
        base.OnAttached();

        AssociatedObject.GettingFocus += OnGettingFocus;
        AssociatedObject.GotFocus += OnGotFocus;
        AssociatedObject.LosingFocus += OnLosingFocus;
        AssociatedObject.LostFocus += OnLostFocus;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.GettingFocus -= OnGettingFocus;
        AssociatedObject.GotFocus -= OnGotFocus;
        AssociatedObject.LosingFocus -= OnLosingFocus;
        AssociatedObject.LostFocus -= OnLostFocus;
        suspended = false;

        base.OnDetaching();
    }

    private void OnGettingFocus(UIElement sender, GettingFocusEventArgs args)
    {
        suspended = suspended && IsOutside(args.OldFocusedElement);
    }

    private void OnGotFocus(object sender, RoutedEventArgs e)
    {
        if (!suspended)
        {
            AssociatedObject.SelectAll();
        }
    }

    private void OnLosingFocus(UIElement sender, LosingFocusEventArgs args)
    {
        suspended = IsOutside(args.NewFocusedElement);
    }

    private void OnLostFocus(object sender, RoutedEventArgs e)
    {
        suspended = suspended && (FocusManager.GetFocusedElement(AssociatedObject.XamlRoot) is not null);
    }

    private bool IsOutside(DependencyObject? element) =>
        (element is null) || (FindRoot(element) != FindRoot(AssociatedObject));

    private static DependencyObject FindRoot(DependencyObject element)
    {
        while (VisualTreeHelper.GetParent(element) is { } parent)
        {
            element = parent;
        }

        return element;
    }
}
