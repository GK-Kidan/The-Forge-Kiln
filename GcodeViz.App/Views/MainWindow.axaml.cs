using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;   
using Avalonia.Platform.Storage;
using GcodeViz.App.ViewModels;  

namespace GcodeViz.App.Views;

public partial class MainWindow : Window
{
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