using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Frontend_interfaz_Multimodal_HMI.Behaviors;

public static class StaggerIn
{
    private const int BaseDelayMs = 120; 
    private const int StepMs = 70;        
    private const int MaxSteps = 10;     

    public static readonly DependencyProperty IndexProperty =
        DependencyProperty.RegisterAttached(
            "Index", typeof(int), typeof(StaggerIn),
            new PropertyMetadata(-1, OnIndexChanged));

    public static int GetIndex(DependencyObject d) => (int)d.GetValue(IndexProperty);
    public static void SetIndex(DependencyObject d, int value) => d.SetValue(IndexProperty, value);

    // 0 = sin preparar, 1 = preparado (invisible), 2 = ya animado
    private static readonly DependencyProperty StateProperty =
        DependencyProperty.RegisterAttached(
            "State", typeof(int), typeof(StaggerIn), new PropertyMetadata(0));

    private static void OnIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement fe || (int)e.NewValue < 0) { return; }
        if ((int)fe.GetValue(StateProperty) != 0) { return; }
        fe.SetValue(StateProperty, 1);

        // Estado inicial: invisible, más abajo y un poco más pequeño
        fe.Opacity = 0;
        fe.RenderTransformOrigin = new Point(0.5, 0.5);
        fe.RenderTransform = new TransformGroup
        {
            Children =
            {
                new ScaleTransform(0.92, 0.92),
                new TranslateTransform(0, 28)
            }
        };

        if (fe.IsLoaded) { Start(fe); }
        else { fe.Loaded += OnLoaded; }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        var fe = (FrameworkElement)sender;
        fe.Loaded -= OnLoaded;
        Start(fe);
    }

    private static void Start(FrameworkElement fe)
    {
        if ((int)fe.GetValue(StateProperty) != 1) { return; }
        fe.SetValue(StateProperty, 2);

        var step = Math.Clamp(GetIndex(fe), 0, MaxSteps);
        var delay = TimeSpan.FromMilliseconds(BaseDelayMs + step * StepMs);
        var easeOut = new QuinticEase { EasingMode = EasingMode.EaseOut };

        var group = (TransformGroup)fe.RenderTransform;
        var scale = (ScaleTransform)group.Children[0];
        var move = (TranslateTransform)group.Children[1];

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320))
        { BeginTime = delay, EasingFunction = easeOut };
        var rise = new DoubleAnimation(28, 0, TimeSpan.FromMilliseconds(450))
        { BeginTime = delay, EasingFunction = easeOut };
        var grow = new DoubleAnimation(0.92, 1, TimeSpan.FromMilliseconds(450))
        { BeginTime = delay, EasingFunction = easeOut };

        // Al terminar se liberan las animaciones y se dejan los valores finales
        fade.Completed += (_, _) =>
        {
            fe.BeginAnimation(UIElement.OpacityProperty, null);
            fe.Opacity = 1;
        };
        rise.Completed += (_, _) =>
        {
            move.BeginAnimation(TranslateTransform.YProperty, null);
            move.Y = 0;
        };
        grow.Completed += (_, _) =>
        {
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = 1;
            scale.ScaleY = 1;
        };

        fe.BeginAnimation(UIElement.OpacityProperty, fade);
        move.BeginAnimation(TranslateTransform.YProperty, rise);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
    }
}
