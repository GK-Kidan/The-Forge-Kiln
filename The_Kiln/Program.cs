using GcodeViz.Core;
    
string? path = CheckPath(args);

if (path is null) return 1;

var info = new FileInfo(path);
if (!info.Exists)
{
    Console.Error.WriteLine($"not found: {path}");
    return 1;
}

var sw = System.Diagnostics.Stopwatch.StartNew();

sw.Stop();

var moves = GcodeParser.Parse(File.ReadLines(path)).ToList();

Console.WriteLine(moves.Count);

var profile = new PrinterProfile();
var run = new List<Move>();

double total = 0;

foreach (Move m in moves)
{
    bool participates = m.Length > 0 && !m.IsZOnly;

    if (participates)
    {
        run.Add(m);
    }
    else
    {
        total += PlanAndTime(run, profile);
        run.Clear();
        total += TimeEstimator.EstimateSeconds(m, profile);
    }
}

total += PlanAndTime(run, profile);

return 0;

static double PlanAndTime(IReadOnlyList<Move> run, PrinterProfile p)
{
    if (run.Count == 0) return 0;

    double[] speeds = TimeEstimator.PlanSpeeds(run, p);

    double t = 0;
    for (int i = 0; i < run.Count; i++)
        t += TimeEstimator.EstimateSeconds(run[i], p, speeds[i], speeds[i + 1]);

    return t;
}

static string? CheckPath(string[] args)
{
    if (args.Length == 0)
    {
        Console.Error.WriteLine("Usage: GCodestat <file.gcode>");
        return null;
    }

    return args[0];
}

/* 
cd The_Kiln                                                                                 
dotnet run -- "C:\Users\Titan\Documents\GitHub\The-Forge-Kiln\GCode_Files\Benchy_Gcode.gcode"
 */