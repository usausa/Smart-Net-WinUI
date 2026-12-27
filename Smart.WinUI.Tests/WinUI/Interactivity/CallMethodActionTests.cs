namespace Smart.WinUI.Interactivity;

using Microsoft.UI.Xaml.Data;

public sealed class CallMethodActionTests
{
    private interface IArgument;

    private sealed class Argument : IArgument;

    private sealed class MethodTarget
    {
        public bool InterfaceCalled { get; private set; }

        public object? InterfaceReceived { get; private set; }

        public bool ObjectCalled { get; private set; }

        public object? ObjectReceived { get; private set; }

        public bool ParameterlessCalled { get; private set; }

        public long LongReceived { get; private set; }

        public DayOfWeek DayReceived { get; private set; }

        public string Failure { get; } = "failed";

        public void InvokeInterface(IArgument argument)
        {
            InterfaceCalled = true;
            InterfaceReceived = argument;
        }

        public void InvokeObject(object argument)
        {
            ObjectCalled = true;
            ObjectReceived = argument;
        }

        public void InvokeParameterless() => ParameterlessCalled = true;

        public void InvokeLong(long value) => LongReceived = value;

        public void InvokeDay(DayOfWeek day) => DayReceived = day;

        public void Fail() => throw new InvalidOperationException(Failure);

        public void FailWith(object argument) => throw new InvalidOperationException($"{Failure} {argument}");
    }

    private sealed class OtherTarget
    {
        public object? ObjectReceived { get; private set; }

        public void InvokeObject(object argument) => ObjectReceived = argument;
    }

    private sealed class OverloadTarget
    {
        public object? Received { get; private set; }

        public void Select(IArgument argument) => Received = argument;

        public void Select(string text) => Received = text;
    }

    private sealed class ParameterlessFirstTarget
    {
        public int ParameterlessCount { get; private set; }

        public List<object?> Received { get; } = [];

        public void Select() => ParameterlessCount++;

        public void Select(string text) => Received.Add(text);
    }

    private sealed class ParameterFirstTarget
    {
        public int ParameterlessCount { get; private set; }

        public object? Received { get; private set; }

        public void Select(string text) => Received = text;

        public void Select() => ParameterlessCount++;
    }

    private sealed class SpecificTarget
    {
        public string Called { get; private set; } = string.Empty;

        public void Select(object argument) => Called = $"object {argument}";

        public void Select(string text) => Called = $"string {text}";
    }

    private sealed class NullConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, string? language) => null;

        public object ConvertBack(object? value, Type targetType, object? parameter, string? language) => throw new NotSupportedException();
    }

    [Fact]
    public void ResolvesMethodWhenArgumentIsAssignableToParameterType()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var argument = new Argument();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeInterface),
                MethodParameter = argument
            };

            // Act
            action.Execute(null, null);

            // Assert
            Assert.True(target.InterfaceCalled);
            Assert.Same(argument, target.InterfaceReceived);
        });
    }

    [Fact]
    public void PassesEventParameterWhenMethodParameterIsNotSet()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeObject)
            };

            // Act
            action.Execute(null, "eventArgument");

            // Assert
            Assert.True(target.ObjectCalled);
            Assert.Equal("eventArgument", target.ObjectReceived);
        });
    }

    [Fact]
    public void PassesMethodParameterWhenSet()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeObject),
                MethodParameter = "methodParameter"
            };

            // Act
            action.Execute(null, "eventArgument");

            // Assert
            Assert.True(target.ObjectCalled);
            Assert.Equal("methodParameter", target.ObjectReceived);
        });
    }

    [Fact]
    public void CallsMethodOfSenderWhenTargetObjectIsNotSet()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var sender = new MethodTarget();
            var action = new CallMethodAction
            {
                MethodName = nameof(MethodTarget.InvokeObject)
            };

            // Act
            var result = action.Execute(sender, "eventArgument");

            // Assert
            Assert.True((bool)result);
            Assert.True(sender.ObjectCalled);
        });
    }

    [Fact]
    public void PassesNullWhenConverterReturnsNull()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeObject),
                Converter = new NullConverter()
            };

            // Act
            action.Execute(null, "eventArgument");

            // Assert
            Assert.True(target.ObjectCalled);
            Assert.Null(target.ObjectReceived);
        });
    }

    [Fact]
    public void PassesNullWhenMethodParameterIsSetToNull()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeObject),
                MethodParameter = null
            };

            // Act
            action.Execute(null, "eventArgument");

            // Assert
            Assert.True(target.ObjectCalled);
            Assert.Null(target.ObjectReceived);
        });
    }

    [Fact]
    public void CallsParameterlessMethod()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeParameterless)
            };

            // Act
            action.Execute(null, "eventArgument");

            // Assert
            Assert.True(target.ParameterlessCalled);
        });
    }

    [Fact]
    public void ConvertsWideningArgumentToMethodParameterType()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeLong)
            };

            // Act
            action.Execute(null, 42);

            // Assert
            Assert.Equal(42L, target.LongReceived);
        });
    }

    [Fact]
    public void ConvertsEnumArgumentFromUnderlyingValue()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeDay)
            };

            // Act
            action.Execute(null, 3);

            // Assert
            Assert.Equal(DayOfWeek.Wednesday, target.DayReceived);
        });
    }

    [Fact]
    public void ResolvesAgainWhenMethodNameChanged()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeObject)
            };
            action.Execute(null, "eventArgument");

            // Act
            action.MethodName = nameof(MethodTarget.InvokeParameterless);
            action.Execute(null, "eventArgument");

            // Assert
            Assert.True(target.ObjectCalled);
            Assert.True(target.ParameterlessCalled);
        });
    }

    [Fact]
    public void ResolvesAgainWhenTargetTypeChanged()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var first = new MethodTarget();
            var second = new OtherTarget();
            var action = new CallMethodAction
            {
                TargetObject = first,
                MethodName = nameof(MethodTarget.InvokeObject)
            };
            action.Execute(null, "first");

            // Act
            action.TargetObject = second;
            action.Execute(null, "second");

            // Assert
            Assert.Equal("first", first.ObjectReceived);
            Assert.Equal("second", second.ObjectReceived);
        });
    }

    [Fact]
    public void ResolvesAgainWhenMethodParameterTypeChanged()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new OverloadTarget();
            var argument = new Argument();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(OverloadTarget.Select),
                MethodParameter = argument
            };
            action.Execute(null, null);
            var first = target.Received;

            // Act
            action.MethodParameter = "text";
            action.Execute(null, null);

            // Assert
            Assert.Same(argument, first);
            Assert.Equal("text", target.Received);
        });
    }

    [Fact]
    public void PassesMethodParameterWhenParameterlessOverloadExists()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new ParameterlessFirstTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(ParameterlessFirstTarget.Select),
                MethodParameter = "text"
            };

            // Act
            action.Execute(null, null);

            // Assert
            Assert.Equal(["text"], target.Received);
            Assert.Equal(0, target.ParameterlessCount);
        });
    }

    [Fact]
    public void PassesNullMethodParameterWhenParameterlessOverloadExists()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new ParameterlessFirstTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(ParameterlessFirstTarget.Select),
                MethodParameter = null
            };

            // Act
            action.Execute(null, new Argument());

            // Assert
            Assert.Equal([null], target.Received);
            Assert.Equal(0, target.ParameterlessCount);
        });
    }

    [Fact]
    public void CallsParameterlessOverloadWhenArgumentIsNull()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new ParameterFirstTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(ParameterFirstTarget.Select)
            };

            // Act
            action.Execute(null, null);

            // Assert
            Assert.Equal(1, target.ParameterlessCount);
        });
    }

    [Fact]
    public void IgnoresMethodWhenMethodParameterIsNotAssignable()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new MethodTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(MethodTarget.InvokeInterface),
                MethodParameter = "text"
            };

            // Act
            action.Execute(null, new Argument());

            // Assert
            Assert.False(target.InterfaceCalled);
        });
    }

    [Fact]
    public void CallsParameterlessOverloadWhenEventArgumentIsNotAssignable()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new ParameterFirstTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(ParameterFirstTarget.Select)
            };

            // Act
            action.Execute(null, new Argument());

            // Assert
            Assert.Null(target.Received);
            Assert.Equal(1, target.ParameterlessCount);
        });
    }

    [Fact]
    public void CallsMostSpecificOverload()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new SpecificTarget();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(SpecificTarget.Select)
            };

            // Act
            action.Execute(null, "text");

            // Assert
            Assert.Equal("string text", target.Called);
        });
    }

    [Fact]
    public void ResolvesAgainWhenEventArgumentTypeChanged()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var target = new OverloadTarget();
            var argument = new Argument();
            var action = new CallMethodAction
            {
                TargetObject = target,
                MethodName = nameof(OverloadTarget.Select)
            };
            action.Execute(null, argument);
            var first = target.Received;

            // Act
            action.Execute(null, "text");

            // Assert
            Assert.Same(argument, first);
            Assert.Equal("text", target.Received);
        });
    }

    [Fact]
    public void ThrowsOriginalExceptionWhenMethodThrows()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var action = new CallMethodAction
            {
                TargetObject = new MethodTarget(),
                MethodName = nameof(MethodTarget.Fail)
            };

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => action.Execute(null, "eventArgument"));

            // Assert
            Assert.Equal("failed", exception.Message);
        });
    }

    [Fact]
    public void ThrowsOriginalExceptionWhenMethodWithArgumentThrows()
    {
        XamlThread.Run(static () =>
        {
            // Arrange
            var action = new CallMethodAction
            {
                TargetObject = new MethodTarget(),
                MethodName = nameof(MethodTarget.FailWith)
            };

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => action.Execute(null, "eventArgument"));

            // Assert
            Assert.Equal("failed eventArgument", exception.Message);
        });
    }
}
