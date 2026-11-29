namespace DeliveryRoutes.Backend;

public static class PackageFile
{
    public static List<Package> Load(string path, Graph<string> city)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"No se encontró el archivo: {path}");

        var pickups = new Dictionary<int, (string loc, int line)>();
        var deliveries = new Dictionary<int, (string loc, int line)>();
        int lineNo = 0;

        foreach (var raw in File.ReadAllLines(path))
        {
            lineNo++;
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;

            var parts = line.Split(',');
            if (parts.Length != 3)
                throw new FormatException($"packages.txt línea {lineNo}: se esperaban 3 campos.");

            var loc = parts[0].Trim();
            var action = parts[1].Trim();
            var idStr = parts[2].Trim();

            if (!city.Contains(loc))
                throw new InvalidDataException($"packages.txt línea {lineNo}: ubicación '{loc}' no existe.");

            if (!int.TryParse(idStr, out var id) || id <= 0)
                throw new FormatException($"packages.txt línea {lineNo}: id inválido '{idStr}'.");

            if (action.Equals("Pickup", StringComparison.OrdinalIgnoreCase))
            {
                if (pickups.ContainsKey(id)) throw new InvalidDataException($"packages.txt línea {lineNo}: paquete {id} tiene dos recogidas.");
                pickups[id] = (loc, lineNo);
            }
            else if (action.Equals("Delivery", StringComparison.OrdinalIgnoreCase))
            {
                if (deliveries.ContainsKey(id)) throw new InvalidDataException($"packages.txt línea {lineNo}: paquete {id} tiene dos entregas.");
                deliveries[id] = (loc, lineNo);
            }
            else throw new FormatException($"packages.txt línea {lineNo}: acción inválida '{action}'.");
        }

        var allIds = pickups.Keys.Union(deliveries.Keys).OrderBy(x => x).ToList();
        var result = new List<Package>();
        foreach (var id in allIds)
        {
            if (!pickups.ContainsKey(id))
                throw new InvalidDataException($"packages.txt línea {deliveries[id].line}: el paquete {id} no tiene recogida.");
            if (!deliveries.ContainsKey(id))
                throw new InvalidDataException($"packages.txt línea {pickups[id].line}: el paquete {id} no tiene entrega.");
            result.Add(new Package(id, pickups[id].loc, deliveries[id].loc));
        }
        return result;
    }
}