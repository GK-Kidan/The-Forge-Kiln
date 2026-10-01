using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;   
using Avalonia.Platform.Storage;
using GcodeViz.App.ViewModels;  
using Avalonia.Input;
using GcodeViz.App.Views;

namespace GcodeViz.App.Views;

public partial class MainWindow : Window
{
    private void On3DPressed(object? sender, PointerPressedEventArgs e)
    => View3D.BeginDrag(e.GetPosition(View3D));
    
    private void On3DMoved(object? sender, PointerEventArgs e)
        => View3D.Drag(e.GetPosition(View3D));

    private void On3DReleased(object? sender, PointerReleasedEventArgs e)
        => View3D.EndDrag();

    private void On3DWheel(object? sender, PointerWheelEventArgs e)
        => View3D.Zoom(e.Delta.Y);

    public MainWindow()
    {
        InitializeComponent();
    }
    

    private async void OnOpenClicked(object? sender, RoutedEventArgs e)
    {

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open G-code",
            AllowMultiple = false
        });

        if (files.Count == 0) return;

        var vm = (MainViewModel)DataContext!;
        try
        {
            await vm.LoadFileAsync(files[0].Path.LocalPath);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }
}