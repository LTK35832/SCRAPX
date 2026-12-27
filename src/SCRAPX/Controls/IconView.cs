using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SCRAPX.Controls;

/// <summary>
/// Контурная иконка из геометрии (сетка 24x24). Цвет берётся из Foreground и наследуется от родителя,
/// поэтому иконка автоматически меняет цвет при наведении и выборе. Внешний вид задаётся стилем в Themes/Controls.xaml.
/// </summary>
public class IconView : Control
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data), typeof(Geometry), typeof(IconView), new PropertyMetadata(null));

    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness), typeof(double), typeof(IconView), new PropertyMetadata(1.6));

    static IconView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(IconView), new FrameworkPropertyMetadata(typeof(IconView)));
    }

    public Geometry? Data
    {
        get => (Geometry?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }
}
