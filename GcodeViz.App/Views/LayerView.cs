using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Input;
using GcodeViz.Core;
using System;
using System.Linq;

namespace GcodeViz.App.Views;

public class LayerView : Control
{
    private double _zoom = 1.0;
    private Point _pan;
    private Point _lastPointer;
    private bool _dragging;
    
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {   
        base.OnSizeChanged(e);
        InvalidateVisual();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        Point cursor = e.GetPosition(this);
        double factor = e.Delta.Y > 0 ? 1.1 : 1 / 1.1;

        Point before = cursor - _pan;

        _zoom *= factor;
        _pan = cursor - before * factor;

        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        _dragging = true;
        _lastPointer = e.GetPosition(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (!_dragging) return;

        Point now = e.GetPosition(this);
        _pan += now - _lastPointer;
        _lastPointer = now;
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        _dragging = false;
    }

    static readonly Pen ExtrusionPen = new(Brushes.Orange, 1);
    static readonly Pen TravelPen = new(Brushes.LightGray, 0.5);
    public static readonly StyledProperty<ToolpathModel?> ModelProperty =
    AvaloniaProperty.Register<LayerView, ToolpathModel?>(nameof(Model));

    public ToolpathModel? Model
    {
        get => GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

    public static readonly StyledProperty<double> LayerIndexProperty =
    AvaloniaProperty.Register<LayerView, double>(nameof(LayerIndex));

    public double LayerIndex
    {
        get => GetValue(LayerIndexProperty);
        set => SetValue(LayerIndexProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Model is null) return;

        int index = (int)LayerIndex;
        if (index < 0 || index >= Model.Layers.Count) return;

        double modelWidth = Model.MaxX - Model.MinX;
        double modelHeight = Model.MaxY - Model.MinY;


        const double padding = 20;
        double scale = Math.Min(
            (Bounds.Width - padding * 2) / modelWidth,
            (Bounds.Height - padding * 2) / modelHeight);

        var model = Model;

        context.FillRectangle(Brushes.White, new Rect(Bounds.Size));

        Point ToScreen(Vec3 v) => new Point(
            (v.X - model.MinX) * scale * _zoom + _pan.X,
            (model.MaxY - v.Y) * scale * _zoom + _pan.Y);

        foreach (Move move in Model.Layers[index].Where(m => m.Type is SegmentType.Extrusion or SegmentType.Travel))
        {
            Pen pen = move.Type switch
            {
                SegmentType.Extrusion => ExtrusionPen,
                SegmentType.Travel => TravelPen
            };
            
            context.DrawLine(pen, ToScreen(move.Start), ToScreen(move.End));
            
        }
    }
    static LayerView()
    {
        AffectsRender<LayerView>(ModelProperty, LayerIndexProperty);
    }
}