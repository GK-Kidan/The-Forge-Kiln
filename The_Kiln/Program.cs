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

var commands = File.ReadLines(path)
    .Select(line => GcodeLexer.Tokenise(line).FirstOrDefault())
    .Where(w => w.Letter != '\0')
    .Select(w => $"{w.Letter}{w.Value}");

var counts = commands
    .GroupBy(c => c)
    .ToDictionary(g => g.Key, g => g.Count());

sw.Stop();

var moves = GcodeParser.Parse(File.ReadLines(path)).ToList();

/*
double netExtrusion = moves.Sum(m => m.Extrusion);
double radius = 1.75 / 2.0;
double volumeMm3 = netExtrusion * Math.PI * radius * radius;
double massGrams = (volumeMm3 / 1000.0) * 1.24;

Console.WriteLine($"filament: {netExtrusion / 1000:F2} m");
Console.WriteLine($"volume:   {volumeMm3 / 1000:F2} cm3");
Console.WriteLine($"mass:     {massGrams:F2} g");
*/

double naiveSeconds = moves
    .Where(m => m.Length > 0 && m.FeedRate > 0)
    .Sum(m => m.Length / (m.FeedRate / 60.0));

var span = TimeSpan.FromSeconds(naiveSeconds);
Console.WriteLine($"naive time: {span:hh\\:mm\\:ss}  ({naiveSeconds:N0} s)");

return 0; 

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