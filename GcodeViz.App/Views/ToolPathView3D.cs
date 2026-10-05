using System;
using GcodeViz.Core;
using System.Numerics;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Silk.NET.OpenGL;
using System.Collections.Generic;
using Avalonia;

namespace GcodeViz.App.Views;

public class ToolpathView3D : OpenGlControlBase
{
    private int[] _layerStarts = [];
    private GL _gl = null!;
    private bool _needsUpload;
    private int _showTravelLocation;
    private uint _vao;
    private uint _vbo;
    private uint _program;
    private int _mvpLocation;
    private int vertexCount;
    private float _yaw = -MathF.PI / 4;
    private float _pitch = 0.6f;
    private float _distance = 170f;
    private Point _lastPointer;
    private bool _dragging;
    public static readonly StyledProperty<bool> ShowTravelProperty =
    AvaloniaProperty.Register<ToolpathView3D, bool>(nameof(ShowTravel));

    public bool ShowTravel
    {
        get => GetValue(ShowTravelProperty);
        set => SetValue(ShowTravelProperty, value);
    }
    public static readonly StyledProperty<double> ElapsedSecondsProperty =
    AvaloniaProperty.Register<ToolpathView3D, double>(nameof(ElapsedSeconds));
    public static readonly StyledProperty<double[]?> TimesProperty =
        AvaloniaProperty.Register<ToolpathView3D, double[]?>(nameof(Times));

    public double[]? Times
    {
        get => GetValue(TimesProperty);
        set => SetValue(TimesProperty, value);
    }
    public double ElapsedSeconds
    {
        get => GetValue(ElapsedSecondsProperty);
        set => SetValue(ElapsedSecondsProperty, value);
    }

    public static readonly StyledProperty<ToolpathModel?> ModelProperty =
    AvaloniaProperty.Register<ToolpathView3D, ToolpathModel?>(nameof(Model));

    public static readonly StyledProperty<int> MinLayerProperty =
    AvaloniaProperty.Register<ToolpathView3D, int>(nameof(MinLayer));

    public int MinLayer
    {
        get => GetValue(MinLayerProperty);
        set => SetValue(MinLayerProperty, value);
    }
    public static readonly StyledProperty<int> MaxLayerProperty =
    AvaloniaProperty.Register<ToolpathView3D, int>(nameof(MaxLayer));

    public int MaxLayer
    {   
        get => GetValue(MaxLayerProperty);
        set => SetValue(MaxLayerProperty, value);
    }


    static ToolpathView3D()
    {
        ElapsedSecondsProperty.Changed.AddClassHandler<ToolpathView3D>((v, _) => v.RequestNextFrameRendering());
        ShowTravelProperty.Changed.AddClassHandler<ToolpathView3D>((v, _) => v.RequestNextFrameRendering());
        ModelProperty.Changed.AddClassHandler<ToolpathView3D>((view, _) => 
        {
            view.MaxLayer = (view.Model?.Layers.Count ?? 1) - 1;
            view._needsUpload = true;
            view.RequestNextFrameRendering();
        });
        MinLayerProperty.Changed.AddClassHandler<ToolpathView3D>((v, _) => v.RequestNextFrameRendering());
        MaxLayerProperty.Changed.AddClassHandler<ToolpathView3D>((v, _) => v.RequestNextFrameRendering());
    }   
    public ToolpathModel? Model
    {
        get => GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

    
    private const string VertexSource = @"#version 300 es
layout (location = 0) in vec3 aPos;
layout (location = 1) in vec4 aColor;
out vec4 vColor;
uniform mat4 uMvp;
void main()
{
    gl_Position = uMvp * vec4(aPos, 1.0);
    vColor = aColor;
}";

    private const string FragmentSource = @"#version 300 es
precision mediump float;
uniform bool uShowTravel;
in vec4 vColor;
out vec4 FragColor;
void main()
{
    if (vColor.a < 0.5 && !uShowTravel) discard;
    FragColor = vec4(vColor.rgb, 1.0);
}";


    private static float[] BuildVertices(ToolpathModel model, out int vertexCount, out int[] layerStarts)
    {
        var list = new List<float>();
        var starts = new int[model.Layers.Count + 1];
        for(int i = 0; i < model.Layers.Count; i++)
        {

            starts[i] = list.Count / 7;

            foreach (Move m in model.Layers[i])
            {
                (float r, float g, float b, float a) = m.Type switch
                {
                    SegmentType.Extrusion => (1.0f, 0.5f, 0.2f, 1.0f),
                    SegmentType.Travel    => (0.3f, 0.3f, 0.35f, 0.0f),
                    SegmentType.Wipe      => (0.5f, 0.2f, 0.5f, 1.0f),
                    _                     => (0.2f, 0.2f, 0.2f, 1.0f)
                };
                
                list.Add((float)m.Start.X);
                list.Add((float)m.Start.Y);
                list.Add((float)m.Start.Z);
                list.Add(r); list.Add(g); list.Add(b); list.Add(a);
                list.Add((float)m.End.X);
                list.Add((float)m.End.Y);
                list.Add((float)m.End.Z);
                list.Add(r); list.Add(g); list.Add(b);  list.Add(a);
            }
        }

        starts[model.Layers.Count] = list.Count / 7;

        vertexCount = list.Count / 7;
        layerStarts = starts;
        return list.ToArray();
    }
    private static uint CompileShader(GL gl, ShaderType type, string source)
    {
        uint shader = gl.CreateShader(type);
        gl.ShaderSource(shader, source);
        gl.CompileShader(shader);

        string log = gl.GetShaderInfoLog(shader);
        if (!string.IsNullOrWhiteSpace(log))
            throw new Exception($"shader compile failed: {log}");

        return shader;
    }

    protected override unsafe void OnOpenGlInit(GlInterface glInterface)
    {
        _gl = GL.GetApi(glInterface.GetProcAddress);

        uint vert = CompileShader(_gl, ShaderType.VertexShader, VertexSource);
        uint frag = CompileShader(_gl, ShaderType.FragmentShader, FragmentSource);

        _program = _gl.CreateProgram();
        _gl.AttachShader(_program, vert);
        _gl.AttachShader(_program, frag);
        _gl.LinkProgram(_program);

        _mvpLocation = _gl.GetUniformLocation(_program, "uMvp");
        _showTravelLocation = _gl.GetUniformLocation(_program, "uShowTravel");

        string log = _gl.GetProgramInfoLog(_program);
        if (!string.IsNullOrWhiteSpace(log))
            throw new Exception($"link failed: {log}");

        _gl.DeleteShader(vert);
        _gl.DeleteShader(frag);

        _vbo = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);

        _vao = _gl.GenVertexArray();
        _gl.BindVertexArray(_vao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);
        _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 7 * sizeof(float), (void*)0);
        _gl.EnableVertexAttribArray(0);
        _gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 7 * sizeof(float), (void*)(3 * sizeof(float)));
        _gl.EnableVertexAttribArray(1);

    }

    protected override unsafe void OnOpenGlRender(GlInterface glInterface, int fb)
    {
        if (_needsUpload && Model is not null)
        {
            float[] verts = BuildVertices(Model, out vertexCount, out _layerStarts);
            Debug.WriteLine($"floats={verts.Length} vertexCount={vertexCount} ratio={verts.Length / (double)vertexCount}");
            _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);
            _gl.BufferData<float>(BufferTargetARB.ArrayBuffer, verts, BufferUsageARB.StaticDraw);
            _needsUpload = false;
        }
        var scaling = (VisualRoot as TopLevel)?.RenderScaling ?? 1;
        _gl.Viewport(0, 0, (uint)(Bounds.Width * scaling), (uint)(Bounds.Height * scaling));
        _gl.ClearColor(0.1f, 0.1f, 0.15f, 1f);
        _gl.Clear(ClearBufferMask.ColorBufferBit);

        if (Model is null)
        {
            RequestNextFrameRendering();
            return;
        }

        _gl.UseProgram(_program);
        _gl.Uniform1(_showTravelLocation, ShowTravel ? 1 : 0);

        float aspect = (float)(Bounds.Width / Bounds.Height);

        var projection = Matrix4x4.CreatePerspectiveFieldOfView(
            MathF.PI / 4,   
            aspect,
            0.1f,          
            1000f);    

        float x = _distance * MathF.Cos(_pitch) * MathF.Cos(_yaw);
        float y = _distance * MathF.Cos(_pitch) * MathF.Sin(_yaw);
        float z = _distance * MathF.Sin(_pitch);

        var view = Matrix4x4.CreateLookAt(
        new Vector3(x, y, z),   
        Vector3.Zero,   
        new Vector3(0, 0, 1));     

        float cx = (float)((Model.MinX + Model.MaxX) / 2);
        float cy = (float)((Model.MinY + Model.MaxY) / 2);
        float cz = (float)((Model.MinZ + Model.MaxZ) / 2);

        var modelMatrix = Matrix4x4.CreateTranslation(-cx, -cy, -cz);

        var mvp = modelMatrix * view * projection;
        _gl.UniformMatrix4(_mvpLocation, 1, false, (float*)&mvp);


        _gl.BindVertexArray(_vao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);
        _gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 7 * sizeof(float), (void*)(3 * sizeof(float)));
        _gl.EnableVertexAttribArray(1);
        _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 7 * sizeof(float), (void*)0);
        _gl.EnableVertexAttribArray(0);


        int lastLayer = _layerStarts.Length - 2;
        if (lastLayer < 0) return;

        int lo = Math.Clamp(MinLayer, 0, lastLayer);
        int hi = Math.Clamp(MaxLayer, lo, lastLayer);

        var times = Times;
        int first = _layerStarts[lo];
        int count = _layerStarts[hi + 1] - first;

        if (times is not null && ElapsedSeconds > 0)
        {
            int index = Array.BinarySearch(times, ElapsedSeconds);
            if (index < 0) index = ~index;

            int playbackEnd = Math.Clamp(index * 2, first, first + count);
            count = playbackEnd - first;
        }

        _gl.DrawArrays(PrimitiveType.Lines, first, (uint)count);                
    }

    protected override void OnOpenGlDeinit(GlInterface glInterface)
    {
        _gl.DeleteBuffer(_vbo);
        _gl.DeleteVertexArray(_vao);
        _gl.DeleteProgram(_program);
    }
    public void BeginDrag(Point p) { _dragging = true; _lastPointer = p; }

    public void Drag(Point p)
    {
        if (!_dragging) return;
        _yaw -= (float)(p.X - _lastPointer.X) * 0.01f;
        _pitch = Math.Clamp(_pitch + (float)(p.Y - _lastPointer.Y) * 0.01f, -1.5f, 1.5f);
        _lastPointer = p;
        RequestNextFrameRendering();
    }

    public void EndDrag() => _dragging = false;

    public void Zoom(double delta)
    {
        _distance *= delta > 0 ? 0.9f : 1.1f;
        RequestNextFrameRendering();
    }
}