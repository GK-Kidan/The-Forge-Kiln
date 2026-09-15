namespace GcodeViz.Core;

public static class GcodeLexer
{
    public static IEnumerable<GcodeWord> Tokenise(string line)
    {
        int comment = line.IndexOf(';');
        if (comment >= 0) line = line.Substring(0, comment);

        foreach (string piece in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            char letter = piece[0];
            string valueText = piece.Substring(1);

            if (double.TryParse(valueText, out double value))
            {
                yield return new GcodeWord(letter, value);
            }
        }
    }
}