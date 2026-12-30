namespace Smart.WinUI.Interactivity;

using System.Collections.ObjectModel;

using Microsoft.UI.Xaml.Controls;
using Microsoft.Xaml.Interactivity;

public sealed class ScrollIntoOnChangedBehaviorTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private static ObservableCollection<string> CreateItems() =>
        new(Enumerable.Range(0, 100).Select(static x => $"item{x}"));

    private static ListView CreateListView(ObservableCollection<string> items, ScrollIntoOnChangedBehavior behavior)
    {
        var listView = new ListView { ItemsSource = items, Width = 200, Height = 100 };
        Interaction.GetBehaviors(listView).Add(behavior);
        return listView;
    }

    private static double GetOffset(ListView listView) => listView.FindDescendant<ScrollViewer>()!.VerticalOffset;

    private static void WaitScrolled(ListView listView) => XamlThread.ProcessUntil(() => GetOffset(listView) > 0, Timeout);

    private static void WaitIdle() => XamlThread.ProcessUntil(static () => false, TimeSpan.FromMilliseconds(100));

    [Fact]
    public void ScrollsToLastWhenItemIsAdded()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var items = CreateItems();
            var listView = CreateListView(items, new ScrollIntoOnChangedBehavior());
            using var window = new TestWindow(listView);

            // Act
            items.Add("added");
            WaitScrolled(listView);

            // Assert
            Assert.True(GetOffset(listView) > 0);
        });
    }

    [Fact]
    public void ScrollsToFirstWhenPositionIsFirst()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var items = CreateItems();
            var listView = CreateListView(items, new ScrollIntoOnChangedBehavior { Position = ScrollPosition.First });
            using var window = new TestWindow(listView);
            listView.ScrollIntoView(items[^1]);
            WaitScrolled(listView);

            // Act
            items.Add("added");
            XamlThread.ProcessUntil(() => GetOffset(listView) <= 0, Timeout);

            // Assert
            Assert.Equal(0, GetOffset(listView));
        });
    }

    [Fact]
    public void IgnoresWhenDisabled()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var items = CreateItems();
            var listView = CreateListView(items, new ScrollIntoOnChangedBehavior { Enabled = false });
            using var window = new TestWindow(listView);

            // Act
            items.Add("added");
            WaitIdle();

            // Assert
            Assert.Equal(0, GetOffset(listView));
        });
    }

    [Fact]
    public void IgnoresWhenItemIsRemoved()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var items = CreateItems();
            var listView = CreateListView(items, new ScrollIntoOnChangedBehavior());
            using var window = new TestWindow(listView);

            // Act
            items.RemoveAt(50);
            WaitIdle();

            // Assert
            Assert.Equal(0, GetOffset(listView));
        });
    }

    [Fact]
    public void FollowsItemsSourceChanged()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var old = CreateItems();
            var current = CreateItems();
            var listView = CreateListView(old, new ScrollIntoOnChangedBehavior());
            using var window = new TestWindow(listView);
            listView.ItemsSource = current;

            // Act
            old.Add("added");
            WaitIdle();
            var before = GetOffset(listView);
            current.Add("added");
            WaitScrolled(listView);

            // Assert
            Assert.Equal(0, before);
            Assert.True(GetOffset(listView) > 0);
        });
    }

    [Fact]
    public void IgnoresAfterDetached()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var items = CreateItems();
            var behavior = new ScrollIntoOnChangedBehavior();
            var listView = CreateListView(items, behavior);
            using var window = new TestWindow(listView);

            // Act
            behavior.Detach();
            items.Add("added");
            WaitIdle();

            // Assert
            Assert.Equal(0, GetOffset(listView));
        });
    }
}
