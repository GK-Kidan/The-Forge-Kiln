namespace GcodeViz.Core;

public static class GcodeParser
{
    public static IEnumerable<Move> Parse(IEnumerable<string> lines)
    {
        var state = new MachineState();
        int lineNumber = 0;   

        foreach (string line in lines)
        {
            lineNumber++;
            
            if (line.StartsWith(";LAYER_CHANGE"))
            {
                state.LayerIndex++;
                continue;
            }
            
            double? x = null, y = null, z = null, e = null, f = null, g = null, m = null;

            foreach (var word in GcodeLexer.Tokenise(line))
            {
                switch (word.Letter)
                {
                    case 'G': g = word.Value; break;
                    case 'X': x = word.Value; break;
                    case 'Y': y = word.Value; break;
                    case 'Z': z = word.Value; break;
                    case 'E': e = word.Value; break;
                    case 'F': f = word.Value; break;
                    case 'M': m = word.Value; break;
                }
            }

            switch (g)
            {
                case 90: state.XyzMode = PositioningMode.Absolute; continue;
                case 91: state.XyzMode = PositioningMode.Relative; continue;
                case 92: {
                        if (x.HasValue) state.X = x.Value;
                        if (y.HasValue) state.Y = y.Value;
                        if (z.HasValue) state.Z = z.Value;
                        if (e.HasValue) state.E = e.Value;
                        continue;
                }
            }

            switch (m)
            {
                case 82: state.ExtruderMode = PositioningMode.Absolute; continue;
                case 83: state.ExtruderMode = PositioningMode.Relative; continue; 
            }

            if (g != 0 && g != 1) continue;

            var start = new Vec3(state.X, state.Y, state.Z);

            double newX = Resolve(x, state.X, state.XyzMode);
            double newY = Resolve(y, state.Y, state.XyzMode);
            double newZ = Resolve(z, state.Z, state.XyzMode);


            var end = new Vec3(newX, newY, newZ);
            double feedRate = f ?? state.FeedRate;
            double extrusion = state.ExtruderMode == PositioningMode.Relative
                ? (e ?? 0)
                : (e.HasValue ? e.Value - state.E : 0);
            
            yield return new Move(start, end, extrusion, feedRate, lineNumber, state.LayerIndex);
            

            state.X = newX;
            state.Y = newY;
            state.Z = newZ;
            state.FeedRate = feedRate;
            state.E += extrusion;

        }
        static double Resolve(double? value, double current, PositioningMode mode) =>
            value.HasValue
                ? (mode == PositioningMode.Absolute ? value.Value : current + value.Value)
                : current;
        
    }
}
