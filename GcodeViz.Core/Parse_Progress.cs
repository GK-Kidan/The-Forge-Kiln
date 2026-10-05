namespace GcodeViz.Core;


public static class Parse_Loader
{
    public readonly record struct ParseProgress(double Fraction, int MoveCount);
    
    public static IEnumerable<Move> ParseFile(string path, IProgress<ParseProgress>? progress = null)
    {
        return GcodeParser.Parse(ReadLinesWithProgress(path, progress));
    }

    private static IEnumerable<string> ReadLinesWithProgress(string path, IProgress<ParseProgress>? progress)
    {
        using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream);

        int n = 0;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (++n % 5000 == 0)
                progress?.Report(new ParseProgress((double)stream.Position / stream.Length, n));

            yield return line;
        }
    }
}