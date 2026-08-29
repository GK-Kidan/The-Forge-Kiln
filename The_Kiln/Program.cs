// 2. check file exists, bail if not
string? path = CheckPath(args);

if (path is null) return 1;

var info = new FileInfo(path);
if (!info.Exists)
{
    Console.Error.WriteLine($"not found: {path}");
    return 1;
}

// 3. start stopwatch, loop the file counting things
int totalLines = 0;
int blankLines = 0;
int commentLines = 0;
int inlineComments = 0;

var sw = System.Diagnostics.Stopwatch.StartNew();

foreach (string line in File.ReadLines(path))
{
    totalLines++;
    if (string.IsNullOrWhiteSpace(line))
    {
        blankLines++;
        continue;
    }

    string trimmed = line.TrimStart();
    if (trimmed.StartsWith(';'))
    {
        commentLines++;
        continue;
    }

    if (line.Contains(';'))
    {
        inlineComments++;
    }
}

// 4. stop stopwatch
sw.Stop();

double sizeMiB = info.Length / 1024.0 / 1024.0;

double seconds = sw.Elapsed.TotalSeconds;
double mibPerSec = seconds > 0 ? sizeMiB / seconds : 0;

// 5. print report
Console.WriteLine($"file:       {info.Name}");
Console.WriteLine($"size:       {info.Length:N0} bytes ({sizeMiB:F2} MiB)");
Console.WriteLine($"lines:      {totalLines:N0}");
Console.WriteLine($"blank:      {blankLines:N0}");
Console.WriteLine($"comments:   {commentLines:N0}");
Console.WriteLine($"inline:     {inlineComments:N0}");
Console.WriteLine($"elapsed:    {sw.Elapsed.TotalMilliseconds:F1} ms");
Console.WriteLine($"throughput: {mibPerSec:F1} MiB/s");

return 0;

// 1. check args, bail if bad
static string? CheckPath(string[] args)
{
    if (args.Length == 0)
    {
        Console.Error.WriteLine("Usage: GCodestat <file.gcode>");
        return null;
    }

    return args[0];
}
