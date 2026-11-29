namespace DeliveryRoutes.Backend;

public class RoutePlanner
{
    private readonly Graph<string> _city;
    private readonly IReadOnlyList<Package> _packages;
    private readonly string _start;
    private readonly ShortestPaths<string> _sp;
    private readonly List<string> _points;

    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        _city = city;
        _packages = packages;
        _start = start;

        if (!city.Contains(start))
            throw new InvalidDataException($"La posición inicial '{start}' no existe en el mapa.");

        _points = new List<string> { start };
        foreach (var p in packages)
        {
            if (!_points.Contains(p.Pickup)) _points.Add(p.Pickup);
            if (!_points.Contains(p.Delivery)) _points.Add(p.Delivery);
        }

        _sp = new ShortestPaths<string>(city, _points);

        foreach (var a in _points)
            foreach (var b in _points)
                if (!a.Equals(b) && double.IsPositiveInfinity(_sp.Distance(a, b)))
                    throw new InvalidDataException($"No hay camino de '{a}' a '{b}'.");
    }

    public List<string> PathBetween(string a, string b) => _sp.Path(a, b);
    public double DistanceBetween(string a, string b) => _sp.Distance(a, b);

    public double TotalDistance(List<Stop> route)
    {
        double total = 0;
        string cur = _start;
        foreach (var s in route)
        {
            total += _sp.Distance(cur, s.Location);
            cur = s.Location;
        }
        return total;
    }

    public bool IsValid(List<Stop> route)
    {
        if (route.Count != _packages.Count * 2) return false;

        var packages = _packages.ToDictionary(p => p.Id);
        var picked = new HashSet<int>();
        var delivered = new HashSet<int>();

        foreach (var stop in route)
        {
            if (!packages.TryGetValue(stop.PackageId, out var package))
                return false;

            if (!_city.Contains(stop.Location)) return false;

            if (stop.Kind == StopKind.Pickup)
            {
                if (stop.Location != package.Pickup) return false;
                if (!picked.Add(stop.PackageId)) return false;
            }
            else if (stop.Kind == StopKind.Delivery)
            {
                if (stop.Location != package.Delivery) return false;
                if (!picked.Contains(stop.PackageId)) return false;
                if (!delivered.Add(stop.PackageId)) return false;
            }
            else
            {
                return false;
            }
        }

        return picked.Count == _packages.Count && delivered.Count == _packages.Count;
    }

    public List<Stop> Plan()
    {
        List<Stop> best = null!;
        double bestCost = double.PositiveInfinity;

        var rng = new Random(12345);
        int restarts = 100;

        for (int r = 0; r < restarts; r++)
        {
            var order = r == 0
                ? _packages.ToList()
                : _packages.OrderBy(_ => rng.Next()).ToList();

            var route = BuildByInsertion(order);
            route = ImproveByRelocation(route, rng);

            var cost = TotalDistance(route);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = route;
            }
        }
        return best;
    }

    private List<Stop> BuildByInsertion(List<Package> order)
    {
        var route = new List<Stop>();
        foreach (var pkg in order)
            InsertPackageBest(route, pkg);
        return route;
    }

    private void InsertPackageBest(List<Stop> route, Package pkg)
    {
        double bestCost = double.PositiveInfinity;
        List<Stop>? bestCandidate = null;

        var pickupStop = new Stop(pkg.Pickup, StopKind.Pickup, pkg.Id);
        var deliveryStop = new Stop(pkg.Delivery, StopKind.Delivery, pkg.Id);
        int n = route.Count;

        for (int pickupIndex = 0; pickupIndex <= n; pickupIndex++)
        {
            for (int deliveryIndex = pickupIndex + 1; deliveryIndex <= n + 1; deliveryIndex++)
            {
                var candidate = new List<Stop>(route);
                candidate.Insert(pickupIndex, pickupStop);
                candidate.Insert(deliveryIndex, deliveryStop);

                double cost = TotalDistance(candidate);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestCandidate = candidate;
                }
            }
        }

        if (bestCandidate is null)
            throw new InvalidOperationException($"No fue posible insertar el paquete {pkg.Id}.");

        route.Clear();
        route.AddRange(bestCandidate);
    }

    private List<Stop> ImproveByRelocation(List<Stop> route, Random rng)
    {
        bool improved = true;
        int iter = 0;
        double curCost = TotalDistance(route);
        var pkgOrder = _packages.ToList();

        while (improved && iter++ < 50)
        {
            improved = false;
            for (int i = pkgOrder.Count - 1; i > 0; i--)
            {
                int k = rng.Next(i + 1);
                (pkgOrder[i], pkgOrder[k]) = (pkgOrder[k], pkgOrder[i]);
            }

            foreach (var pkg in pkgOrder)
            {
                var without = route.Where(s => s.PackageId != pkg.Id).ToList();
                var candidate = new List<Stop>(without);
                InsertPackageBest(candidate, pkg);
                double newCost = TotalDistance(candidate);

                if (newCost < curCost - 0.5)
                {
                    route = candidate;
                    curCost = newCost;
                    improved = true;
                }
            }
        }
        return route;
    }
}