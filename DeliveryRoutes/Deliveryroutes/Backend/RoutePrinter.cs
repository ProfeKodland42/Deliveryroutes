using System.Globalization;

namespace DeliveryRoutes.Backend;

public static class RoutePrinter
{
    public static void Print(
        string start,
        IReadOnlyList<Package> packages,
        Graph<string> city,
        int twoWayCount,
        int oneWayCount,
        List<Stop> route,
        RoutePlanner planner)
    {
        Console.WriteLine($"Posición inicial: {start}");
        Console.WriteLine($"Paquetes: {packages.Count}");
        Console.WriteLine($"Ubicaciones: {city.VertexCount}");
        int totalStreets = twoWayCount + oneWayCount;
        Console.WriteLine($"Calles: {totalStreets} ({oneWayCount} de un solo sentido)");
        Console.WriteLine();

        var groups = new List<(string Loc, List<Stop> Stops)>();
        foreach (var s in route)
        {
            if (groups.Count > 0 && groups[^1].Loc == s.Location)
                groups[^1].Stops.Add(s);
            else
                groups.Add((s.Location, new List<Stop> { s }));
        }

        string cur = start;
        double total = 0;
        int order = 1;

        foreach (var g in groups)
        {
            double meters = planner.DistanceBetween(cur, g.Loc);
            total += meters;

            var deliveries = g.Stops.Where(s => s.Kind == StopKind.Delivery)
                                    .Select(s => s.PackageId).ToList();
            var pickups = g.Stops.Where(s => s.Kind == StopKind.Pickup)
                                 .Select(s => s.PackageId).ToList();

            var actions = new List<string>();
            if (deliveries.Count > 0)
                actions.Add(deliveries.Count == 1
                    ? $"entregar paquete {deliveries[0]}"
                    : $"entregar paquetes {string.Join(" y ", deliveries)}");
            if (pickups.Count > 0)
                actions.Add(pickups.Count == 1
                    ? $"recoger paquete {pickups[0]}"
                    : $"recoger paquetes {string.Join(" y ", pickups)}");

            string actionText = string.Join(" y ", actions);

            if (g.Loc == cur)
            {
                Console.WriteLine($"{order}. En {g.Loc}: {actionText}.");
            }
            else
            {
                Console.WriteLine($"{order}. Ir de {cur} a {g.Loc} ({meters:0} m): {actionText}.");
                var path = planner.PathBetween(cur, g.Loc);
                Console.WriteLine($"   Camino: {string.Join(" -> ", path)}");
            }
            cur = g.Loc;
            order++;
        }

        Console.WriteLine();
        Console.WriteLine("Todos los paquetes fueron recogidos y entregados.");
        Console.WriteLine($"Recorrido total: {(total / 1000.0).ToString("0.00", CultureInfo.InvariantCulture)} km");
    }
}