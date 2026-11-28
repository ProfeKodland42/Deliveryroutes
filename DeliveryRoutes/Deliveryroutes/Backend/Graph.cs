namespace DeliveryRoutes.Backend;

public class Graph<T> where T : notnull
{
    private readonly Dictionary<T, List<Edge<T>>> _adj = new();
    public bool Directed { get; }

    public Graph(bool directed = false) => Directed = directed;

    public void AddVertex(T v)
    {
        if (!_adj.ContainsKey(v)) _adj[v] = new List<Edge<T>>();
    }

    public void AddEdge(T from, T to, double w)
    {
        AddVertex(from);
        AddVertex(to);
        _adj[from].Add(new Edge<T>(from, to, w));
        if (!Directed) _adj[to].Add(new Edge<T>(to, from, w));
    }

    public IEnumerable<T> Vertices => _adj.Keys;

    public IEnumerable<Edge<T>> Neighbors(T v) =>
        _adj.TryGetValue(v, out var l) ? l : Enumerable.Empty<Edge<T>>();

    public bool Contains(T v) => _adj.ContainsKey(v);
    public int VertexCount => _adj.Count;
}