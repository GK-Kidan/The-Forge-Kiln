using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using System.IO;
using System.Linq;
using GcodeViz.Core;

namespace GcodeViz.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public string EstimatedTimeText => TimeSpan.FromSeconds(EstimatedSeconds).ToString(@"hh\:mm\:ss");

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
        FileName = Path.GetFileName(path);

        var result = await Task.Run(() =>
        {
            var moves = GcodeParser.Parse(File.ReadLines(path)).ToList();
            var analysis = GcodeAnalyser.Analyse(moves, new PrinterProfile());
            var toolpath = ToolpathModel.Build(moves);
            return (analysis, toolpath);
        });

    Toolpath = result.toolpath;
    MoveCount = result.analysis.MoveCount;
    LayerCount = result.analysis.LayerCount;
    FilamentMetres = result.analysis.FilamentMetres;
    FilamentGrams = result.analysis.FilamentGrams;
    EstimatedSeconds = result.analysis.EstimatedSeconds;
    }
}