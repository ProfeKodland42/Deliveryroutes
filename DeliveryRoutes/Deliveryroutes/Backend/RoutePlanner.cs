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
        var picked = new HashSet<int>();
        var delivered = new HashSet<int>();
        foreach (var s in route)
        {
            if (s.Kind == StopKind.Pickup)
            {
                if (!picked.Add(s.PackageId)) return false;
            }
            else
            {
                if (!picked.Contains(s.PackageId)) return false;
                if (!delivered.Add(s.PackageId)) return false;
            }
        }
        return delivered.Count == _packages.Count;
    }

    public List<Stop> Plan()
    {
        List<Stop> best = null!;
        double bestCost = double.PositiveInfinity;

        var rng = new Random(12345);
        int restarts = 30;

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
        int bestI = 0, bestJ = 0;
        var pickupStop = new Stop(pkg.Pickup, StopKind.Pickup, pkg.Id);
        var deliveryStop = new Stop(pkg.Delivery, StopKind.Delivery, pkg.Id);

        int n = route.Count;
        for (int i = 0; i <= n; i++)
        {
            for (int j = i; j <= n; j++)
            {
                var candidate = new List<Stop>(n + 2);
                for (int k = 0; k < i; k++) candidate.Add(route[k]);
                candidate.Add(pickupStop);
                for (int k = i; k < j; k++) candidate.Add(route[k]);
                candidate.Add(deliveryStop);
                for (int k = j; k < n; k++) candidate.Add(route[k]);

                double cost = TotalDistance(candidate);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestI = i;
                    bestJ = j;
                }
            }
        }

        route.Insert(bestI, pickupStop);
        int delIdx = bestJ;
        if (delIdx >= route.Count) delIdx = route.Count;
        route.Insert(delIdx, deliveryStop);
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