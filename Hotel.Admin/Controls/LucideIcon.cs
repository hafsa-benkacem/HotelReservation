using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Hotel.Admin.Controls;

public class LucideIcon : Viewbox
{
    private readonly Path _path;

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(Geometry), typeof(LucideIcon),
        new PropertyMetadata(null, (d, e) => ((LucideIcon)d)._path.Data = e.NewValue as Geometry));

    public static readonly DependencyProperty IconBrushProperty = DependencyProperty.Register(
        nameof(IconBrush), typeof(Brush), typeof(LucideIcon),
        new PropertyMetadata(null, (d, _) => ((LucideIcon)d).UpdateStroke()));

    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness), typeof(double), typeof(LucideIcon),
        new PropertyMetadata(1.9, (d, e) => ((LucideIcon)d)._path.StrokeThickness = (double)e.NewValue));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(LucideIcon),
        new PropertyMetadata(16.0, (d, e) =>
        {
            var icon = (LucideIcon)d;
            var s = (double)e.NewValue;
            icon.Width = s;
            icon.Height = s;
        }));

    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public Brush? IconBrush
    {
        get => (Brush?)GetValue(IconBrushProperty);
        set => SetValue(IconBrushProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public LucideIcon()
    {
        Width = 16;
        Height = 16;
        Stretch = Stretch.Uniform;
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Center;

        _path = new Path
        {
            StrokeThickness = 1.9,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = Brushes.Transparent
        };

        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(_path);
        Child = canvas;

        UpdateStroke();
    }

    private void UpdateStroke()
    {
        if (IconBrush != null)
        {
            BindingOperations.ClearBinding(_path, Shape.StrokeProperty);
            _path.Stroke = IconBrush;
        }
        else
        {
            _path.SetBinding(Shape.StrokeProperty, new Binding
            {
                Path = new PropertyPath(TextElement.ForegroundProperty),
                Source = _path
            });
        }
    }
}
