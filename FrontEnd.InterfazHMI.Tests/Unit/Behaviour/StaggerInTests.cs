using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FrontEnd.InterfazHMI.Tests.Support;
using Frontend_interfaz_Multimodal_HMI.Behaviors;

namespace FrontEnd.InterfazHMI.Tests.Unit.Behaviors;

public class StaggerInTests
{
    private static Border NewElement() => new();

    // Sin ventana el elemento nunca queda "cargado": se dispara Loaded a mano.
    private static void RaiseLoaded(FrameworkElement element)
        => element.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));

    private static TransformGroup GroupOf(FrameworkElement element)
        => Assert.IsType<TransformGroup>(element.RenderTransform);

    private sealed class NotAnElement : DependencyObject
    {
    }

    // ---------- propiedad adjunta ----------

    [Fact]
    public void Index_DefaultsToMinusOne()
    {
        StaRunner.Run(() => Assert.Equal(-1, StaggerIn.GetIndex(NewElement())));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(99)]
    public void SetIndex_ThenGetIndex_ReturnsTheSameValue(int index)
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();

            StaggerIn.SetIndex(element, index);

            Assert.Equal(index, StaggerIn.GetIndex(element));
        });
    }

    // ---------- estado inicial ----------

    [Fact]
    public void WithoutAnIndex_TheElementIsLeftUntouched()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();

            Assert.Equal(1, element.Opacity);
            Assert.Same(Transform.Identity, element.RenderTransform);
            Assert.False(element.HasAnimatedProperties);
        });
    }

    [Fact]
    public void ANegativeIndex_LeavesTheElementUntouched()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();

            StaggerIn.SetIndex(element, -1);
            StaggerIn.SetIndex(element, -5);

            Assert.Equal(1, element.Opacity);
            Assert.Same(Transform.Identity, element.RenderTransform);
        });
    }

    [Fact]
    public void ANonFrameworkElement_IsIgnoredWithoutThrowing()
    {
        StaRunner.Run(() =>
        {
            var plain = new NotAnElement();

            var exception = Record.Exception(() => StaggerIn.SetIndex(plain, 2));

            Assert.Null(exception);
            Assert.Equal(2, StaggerIn.GetIndex(plain));
        });
    }

    [Fact]
    public void SettingTheIndex_HidesTheElementAndMovesItDownAndSmaller()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();

            StaggerIn.SetIndex(element, 0);

            Assert.Equal(0, element.Opacity);
            Assert.Equal(new Point(0.5, 0.5), element.RenderTransformOrigin);

            var group = GroupOf(element);
            Assert.Equal(2, group.Children.Count);
            var scale = Assert.IsType<ScaleTransform>(group.Children[0]);
            var move = Assert.IsType<TranslateTransform>(group.Children[1]);
            Assert.Equal(0.92, scale.ScaleX);
            Assert.Equal(0.92, scale.ScaleY);
            Assert.Equal(0, move.X);
            Assert.Equal(28, move.Y);
        });
    }

    [Fact]
    public void WhileTheElementIsNotLoaded_NothingIsAnimatedYet()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();

            StaggerIn.SetIndex(element, 0);

            Assert.False(element.IsLoaded);
            Assert.False(element.HasAnimatedProperties);
            Assert.False(GroupOf(element).Children[0].HasAnimatedProperties);
            Assert.False(GroupOf(element).Children[1].HasAnimatedProperties);
        });
    }

    // ---------- al cargarse ----------

    [Fact]
    public void WhenTheElementLoads_ItStartsFadingRisingAndGrowing()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();
            StaggerIn.SetIndex(element, 2);

            RaiseLoaded(element);

            Assert.True(element.HasAnimatedProperties);
            var group = GroupOf(element);
            Assert.True(group.Children[0].HasAnimatedProperties);
            Assert.True(group.Children[1].HasAnimatedProperties);
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(500)]
    public void AnyIndex_IncludingOnesBeyondTheMaximum_StartsWithoutThrowing(int index)
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();
            StaggerIn.SetIndex(element, index);

            var exception = Record.Exception(() => RaiseLoaded(element));

            Assert.Null(exception);
            Assert.True(element.HasAnimatedProperties);
        });
    }

    [Fact]
    public void LoadedWithoutAnIndex_DoesNotAnimateAnything()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();

            RaiseLoaded(element);

            Assert.False(element.HasAnimatedProperties);
            Assert.Equal(1, element.Opacity);
        });
    }

    // ---------- solo se prepara una vez ----------

    [Fact]
    public void ChangingTheIndexAgain_DoesNotPrepareTheElementTwice()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();
            StaggerIn.SetIndex(element, 0);
            var firstTransform = element.RenderTransform;
            element.Opacity = 0.5; // marca para detectar un reinicio

            StaggerIn.SetIndex(element, 7);

            Assert.Equal(7, StaggerIn.GetIndex(element));
            Assert.Same(firstTransform, element.RenderTransform);
            Assert.Equal(0.5, element.Opacity);
        });
    }

    [Fact]
    public void ChangingTheIndexAfterTheAnimationStarted_DoesNotRestartIt()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();
            StaggerIn.SetIndex(element, 0);
            RaiseLoaded(element);
            var transform = element.RenderTransform;

            StaggerIn.SetIndex(element, 3);

            Assert.Same(transform, element.RenderTransform);
            Assert.True(element.HasAnimatedProperties);
        });
    }

    [Fact]
    public void ALaterValidIndex_PreparesAnElementThatStartedWithANegativeOne()
    {
        StaRunner.Run(() =>
        {
            var element = NewElement();
            StaggerIn.SetIndex(element, -1);

            StaggerIn.SetIndex(element, 1);

            Assert.Equal(0, element.Opacity);
            Assert.IsType<TransformGroup>(element.RenderTransform);
        });
    }

    [Fact]
    public void EachElement_IsPreparedIndependently()
    {
        StaRunner.Run(() =>
        {
            var first = NewElement();
            var second = NewElement();

            StaggerIn.SetIndex(first, 0);

            Assert.Equal(0, first.Opacity);
            Assert.Equal(1, second.Opacity);
            Assert.Same(Transform.Identity, second.RenderTransform);
        });
    }
}
