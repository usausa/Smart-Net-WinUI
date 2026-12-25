namespace Smart.WinUI.Interactivity;

using System.Windows.Input;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.Xaml.Interactivity;

using Windows.System;

public sealed class EnterKeyToCommandBehavior : Behavior<FrameworkElement>
{
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command),
        typeof(ICommand),
        typeof(EnterKeyToCommandBehavior),
        new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(EnterKeyToCommandBehavior),
        new PropertyMetadata(null));

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    private string? text;

    protected override void OnAttached()
    {
        base.OnAttached();

        AssociatedObject.GotFocus += OnGotFocus;
        AssociatedObject.KeyDown += OnKeyDown;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.GotFocus -= OnGotFocus;
        AssociatedObject.KeyDown -= OnKeyDown;

        base.OnDetaching();
    }

    private void OnGotFocus(object sender, RoutedEventArgs e)
    {
        text = (e.OriginalSource as TextBox)?.Text;
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (Command is null)
        {
            return;
        }

        if (e.Key == VirtualKey.Enter)
        {
            if (!e.KeyStatus.WasKeyDown)
            {
                UpdateSource(e.OriginalSource as TextBox);

                if (Command.CanExecute(CommandParameter))
                {
                    Command.Execute(CommandParameter);
                }
            }

            e.Handled = true;
        }
    }

    private void UpdateSource(TextBox? textBox)
    {
        if ((textBox is null) || (textBox.Text == text))
        {
            return;
        }

        var expression = textBox.GetBindingExpression(TextBox.TextProperty);
        if (expression?.ParentBinding.UpdateSourceTrigger is UpdateSourceTrigger.Default or UpdateSourceTrigger.LostFocus)
        {
            expression.UpdateSource();
        }

        text = textBox.Text;
    }
}
