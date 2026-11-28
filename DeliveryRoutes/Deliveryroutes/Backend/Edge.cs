namespace DeliveryRoutes.Backend;

public class Edge<T> where T : notnull
{
    public T From { get; }
    public T To { get; }
    public double Weight { get; }

    public Edge(T from, T to, double weight)
    {
        From = from;
        To = to;
        Weight = weight;
    }
}