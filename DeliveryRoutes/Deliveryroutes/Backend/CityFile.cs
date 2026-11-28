namespace DeliveryRoutes.Backend;

public static class CityFile
{
    public static (Graph<string> graph, int twoWayCount, int oneWayCount) Load(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"No se encontró el archivo: {path}");

        var g = new Graph<string>(directed: true);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int twoWay = 0, oneWay = 0, lineNo = 0;

        foreach (var raw in File.ReadAllLines(path))
        {
            lineNo++;
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;

            var parts = line.Split(',');
            if (parts.Length != 4)
                throw new FormatException($"city.txt línea {lineNo}: se esperaban 4 campos, hay {parts.Length}.");

            var from = parts[0].Trim();
            var to = parts[1].Trim();

            if (!double.TryParse(parts[2].Trim(),
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var dist) || dist <= 0)
                throw new FormatException($"city.txt línea {lineNo}: distancia inválida '{parts[2]}'.");

            var dir = parts[3].Trim();
            bool isTwo;
            if (dir.Equals("TwoWay", StringComparison.OrdinalIgnoreCase)) isTwo = true;
            else if (dir.Equals("OneWay", StringComparison.OrdinalIgnoreCase)) isTwo = false;
            else throw new FormatException($"city.txt línea {lineNo}: sentido inválido '{dir}'.");

            var key = string.CompareOrdinal(from, to) < 0 ? from + "|" + to : to + "|" + from;
            if (!seen.Add(key))
                throw new InvalidDataException($"city.txt línea {lineNo}: calle duplicada {from}-{to}.");

            if (isTwo)
            {
                g.AddEdge(from, to, dist);
                g.AddEdge(to, from, dist);
                twoWay++;
            }
            else
            {
                g.AddEdge(from, to, dist);
                oneWay++;
            }
        }
        return (g, twoWay, oneWay);
    }
}