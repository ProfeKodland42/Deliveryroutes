namespace DeliveryRoutes.Backend;

public class ShortestPaths<T> where T : notnull
{
    private readonly Graph<T> _g;
    private readonly Dictionary<T, Dictionary<T, double>> _dist = new();
    private readonly Dictionary<T, Dictionary<T, T>> _prev = new();

    public ShortestPaths(Graph<T> g, IEnumerable<T> sources)
    {
        _g = g;
        foreach (var s in sources) RunDijkstra(s);
    }

    private void RunDijkstra(T source)
    {
        var dist = new Dictionary<T, double>();
        var prev = new Dictionary<T, T>();
        var pq = new PriorityQueue<T, double>();

        foreach (var v in _g.Vertices) dist[v] = double.PositiveInfinity;
        dist[source] = 0;
        pq.Enqueue(source, 0);

        while (pq.TryDequeue(out var u, out var du))
        {
            if (du > dist[u]) continue;
            foreach (var e in _g.Neighbors(u))
            {
                double nd = du + e.Weight;
                if (nd < dist[e.To])
                {
                    dist[e.To] = nd;
                    prev[e.To] = u;
                    pq.Enqueue(e.To, nd);
                }
            }
        }
        _dist[source] = dist;
        _prev[source] = prev;
    }

    public double Distance(T from, T to) =>
        _dist.TryGetValue(from, out var d) && d.TryGetValue(to, out var v) ? v : double.PositiveInfinity;

    public List<T> Path(T from, T to)
    {
        if (from.Equals(to)) return new List<T> { from };
        if (double.IsPositiveInfinity(Distance(from, to))) return new List<T>();
        var path = new List<T> { to };
        var cur = to;
        var prev = _prev[from];
        while (!cur.Equals(from))
        {
            if (!prev.TryGetValue(cur, out var p)) return new List<T>();
            path.Add(p);
            cur = p;
        }
        path.Reverse();
        return path;
    }
}