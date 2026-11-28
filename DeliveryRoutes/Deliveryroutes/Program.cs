using DeliveryRoutes.Backend;

string cityPath, packagesPath, start;

if (args.Length >= 3)
{
    cityPath = args[0];
    packagesPath = args[1];
    start = args[2];
}
else
{
    Console.Write("Ruta de city.txt: ");
    cityPath = Console.ReadLine()!.Trim();
    Console.Write("Ruta de packages.txt: ");
    packagesPath = Console.ReadLine()!.Trim();
    Console.Write("Posición inicial: ");
    start = Console.ReadLine()!.Trim();
}

try
{
    var (city, twoWay, oneWay) = CityFile.Load(cityPath);
    var packages = PackageFile.Load(packagesPath, city);
    var planner = new RoutePlanner(city, packages, start);

    var sw = System.Diagnostics.Stopwatch.StartNew();
    var route = planner.Plan();
    sw.Stop();

    if (!planner.IsValid(route))
    {
        Console.WriteLine("ERROR: la ruta generada no es válida.");
        return;
    }

    RoutePrinter.Print(start, packages, city, twoWay, oneWay, route, planner);
    Console.WriteLine($"(tiempo de planificación: {sw.ElapsedMilliseconds} ms)");
}
catch (Exception ex)
{
    Console.WriteLine($"ERROR: {ex.Message}");
}