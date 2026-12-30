namespace Smart.WinUI.Interactivity;

using System.ComponentModel;
using System.Reflection;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Xaml.Interactivity;

using Smart.Mvvm.Messaging;

public sealed class RequestTriggerTests
{
    private sealed class RecordingAction : DependencyObject, IAction
    {
        public int Count { get; private set; }

        public object? LastParameter { get; private set; }

        public object Execute(object? sender, object? parameter)
        {
            Count++;
            LastParameter = parameter;
            if (parameter is CancelEventArgs cancel)
            {
                cancel.Cancel = true;
            }
            else if (parameter is ResolveEventArgs resolve)
            {
                resolve.Result = "resolved";
            }

            return true;
        }
    }

    private static RecordingAction Attach<TEventArgs>(RequestTriggerBase<TEventArgs> trigger)
        where TEventArgs : EventArgs
    {
        var action = new RecordingAction();
        trigger.Actions.Add(action);
        Interaction.GetBehaviors(new Border()).Add(trigger);
        Raise(trigger, "OnLoaded");
        return action;
    }

    private static void Raise<TEventArgs>(RequestTriggerBase<TEventArgs> trigger, string methodName)
        where TEventArgs : EventArgs =>
        typeof(RequestTriggerBase<TEventArgs>).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(trigger, [trigger.AssociatedObject, null]);

    [Fact]
    public void EventRequestTriggerPassesParameter()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new EventRequest<int>();
            var action = Attach(new EventRequestTrigger { Request = request });

            // Act
            request.Request(5);

            // Assert
            Assert.Equal(5, action.LastParameter);
        });
    }

    [Fact]
    public void CancelRequestTriggerPassesEventArgs()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new CancelRequest();
            Attach(new CancelRequestTrigger { Request = request });

            // Act
            var cancel = request.IsCancel();

            // Assert
            Assert.True(cancel);
        });
    }

    [Fact]
    public void ResolveRequestTriggerPassesEventArgs()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new ResolveRequest<string>();
            Attach(new ResolveRequestTrigger { Request = request });

            // Act
            var result = request.Resolve();

            // Assert
            Assert.Equal("resolved", result);
        });
    }

    [Fact]
    public void ExecutesActionsWhenAttachedAfterLoaded()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var element = new Border();
            using var window = new TestWindow(element);
            var request = new EventRequest<int>();
            var action = new RecordingAction();
            var trigger = new EventRequestTrigger { Request = request };
            trigger.Actions.Add(action);
            Interaction.GetBehaviors(element).Add(trigger);

            // Act
            request.Request(5);

            // Assert
            Assert.Equal(5, action.LastParameter);
        });
    }

    [Fact]
    public void IgnoresWhileUnloaded()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new EventRequest<int>();
            var trigger = new EventRequestTrigger { Request = request };
            var action = Attach(trigger);
            Raise(trigger, "OnUnloaded");

            // Act
            request.Request(5);

            // Assert
            Assert.Equal(0, action.Count);
        });
    }

    [Fact]
    public void ExecutesActionsOnceAfterReloaded()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new EventRequest<int>();
            var trigger = new EventRequestTrigger { Request = request };
            var action = Attach(trigger);
            Raise(trigger, "OnUnloaded");
            Raise(trigger, "OnLoaded");

            // Act
            request.Request(5);

            // Assert
            Assert.Equal(1, action.Count);
        });
    }

    [Fact]
    public void FollowsRequestChanged()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var old = new EventRequest<int>();
            var current = new EventRequest<int>();
            var trigger = new EventRequestTrigger { Request = old };
            var action = Attach(trigger);

            // Act
            trigger.Request = current;
            old.Request(1);
            current.Request(2);

            // Assert
            Assert.Equal(1, action.Count);
            Assert.Equal(2, action.LastParameter);
        });
    }

    [Fact]
    public void IgnoresAfterDetached()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var request = new EventRequest<int>();
            var trigger = new EventRequestTrigger { Request = request };
            var action = Attach(trigger);

            // Act
            trigger.Detach();
            request.Request(5);

            // Assert
            Assert.Equal(0, action.Count);
        });
    }
}
