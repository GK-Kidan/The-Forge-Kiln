using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace GcodeViz.App.Views;

public class LayerView : Control
{
    public override void Render(DrawingContext context)
    {
        var pen = new Pen(Brushes.Black, 1);
        context.DrawLine(pen, new Point(10, 10), new Point(100, 50));
    }
}