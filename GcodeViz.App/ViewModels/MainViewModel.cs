using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using System.IO;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using GcodeViz.Core;

namespace GcodeViz.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public string EstimatedTimeText => TimeSpan.FromSeconds(EstimatedSeconds).ToString(@"hh\:mm\:ss");
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };

    public MainViewModel()
    {
    _timer.Tick += (_, _) =>
    {
        ElapsedSeconds += 0.016 * PlaybackSpeed;
        if (ElapsedSeconds >= EstimatedSeconds)
        {
            ElapsedSeconds = EstimatedSeconds;
            _timer.Stop();
        }
    };
    }

    [RelayCommand]
    private void TogglePlayback()
    {
        if (_timer.IsEnabled) _timer.Stop();
        else _timer.Start();
    }
    [ObservableProperty] public partial string StatusMessage { get; set; } = "";
    [ObservableProperty] public partial double PlaybackSpeed { get; set; } = 100;
    [ObservableProperty] public partial double LoadFraction { get; set; } = 0;
    [ObservableProperty] public partial int LoadLineCount { get; set; } = 0;
    [ObservableProperty] public partial double[]? Times { get; set; }
    [ObservableProperty] public partial double ElapsedSeconds { get; set; }
    [ObservableProperty] public partial string FileName { get; set; } = "(no file)";
    [ObservableProperty] public partial int LayerCount { get; set; } = 0;
    [ObservableProperty] public partial double FilamentMetres { get; set; } = 0;
    [ObservableProperty] public partial double FilamentGrams { get; set; } = 0;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstimatedTimeText))]
    public partial double EstimatedSeconds { get; set; }
    [ObservableProperty] public partial int MoveCount { get; set; } = 0;
    [ObservableProperty] public partial ToolpathModel? Toolpath { get; set; } = null;
    [ObservableProperty] public partial double CurrentLayer { get; set; } = 0;

    public async Task LoadFileAsync(string path)
    {
        LoadFraction = 0;
        StatusMessage = "Loading...";

        try
        {
            var progress = new Progress<Parse_Loader.ParseProgress>(p =>
            {
                LoadFraction = p.Fraction;
                LoadLineCount = p.MoveCount;
            });

            var result = await Task.Run(() =>
            {
                var moves = Parse_Loader.ParseFile(path, progress).ToList();
                var analysis = GcodeAnalyser.Analyse(moves, new PrinterProfile());
                var toolpath = ToolpathModel.Build(moves);
                return (analysis, toolpath);
            });
            
            LoadFraction = 1;
        
            FileName = Path.GetFileName(path);
            Toolpath = result.toolpath;
            Times = result.analysis.CumulativeMoveTimes.ToArray();
            MoveCount = result.analysis.MoveCount;
            LayerCount = result.analysis.LayerCount;
            FilamentMetres = result.analysis.FilamentMetres;
            FilamentGrams = result.analysis.FilamentGrams;
            EstimatedSeconds = result.analysis.EstimatedSeconds;
            
            StatusMessage = "";
        }
        catch (FileNotFoundException) { StatusMessage = "File not found."; }
        catch (IOException ex)        { StatusMessage = $"Could not read the file: {ex.Message}"; }
        catch (Exception)             { StatusMessage = "This doesn't look like a valid G-code file."; }

    }
}