using Spectre.Console;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MapSearch;

public class OptimizedStart
{
    private const int INF = 1_000_000;

    public static bool Main(bool isRunning)
    {
        List<GraphData> graphs = SelectionScreen();

        int[,] distanceGraph = StarterMatrix(graphs[0].Nodes);

        foreach (var edge in graphs[0].Edges)
            AddEdge(distanceGraph, edge.From, edge.To);

        RunFloydWarshall(distanceGraph, graphs[0].Nodes);
        CalculateAndDisplayOptimizedStart(graphs, distanceGraph);

        var response = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Would you like to continue using the application or exit?").AddChoices("continue", "exit").DefaultValue("exit"));
        return response.Equals("continue");
    }

    private static List<GraphData> SelectionScreen()
    {
        const string _preloadedMap = "Use pre-loaded map";
        const string _createMap = "Create new map";
        AnsiConsole.Write(new Table()
            .AddColumn("[bold yellow]Floyd-Warshall[/]").DoubleBorder()
            .AddRow("[blue]Starting Position Calculator[/]"));

        AnsiConsole.MarkupLine("");
        Thread.Sleep(1500);

        var mapType = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("How would you like to proceed?")
                .AddChoices(
                    _preloadedMap,
                    _createMap));

        List<GraphData> graphTargetOptions = [];
        var graph = new GraphData();

        switch (mapType)
        {
            case _preloadedMap:
                graph = GetPreloadedMap();
                break;

            case _createMap:
                graph = CreateMap();
                break;
        }

        //TODO: display that map
        //var matrix = new Table().

        return SelectNumberOfStartingNodes(graphTargetOptions, graph);
    }

    private static GraphData GetPreloadedMap()
    {
        GraphData graph;
        string inputDirectory = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Input"));
        string[] options = Directory.GetFiles(inputDirectory);

        var load = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Which loaded map would you like to run?")
                .AddChoices(options));

        int selection = options.IndexOf(load);

        string json = File.ReadAllText(options[selection]);
        graph = JsonSerializer.Deserialize<GraphData>(json)!;
        return graph;
    }

    private static GraphData CreateMap()
    {
        GraphData graph = new();
        HashSet<int> seenNodes = [];
        List<int> nodes = [];
        List<Edge> edges = [];

        var buffer = new StringBuilder();
        bool hasMoreEdges = true;
        int edgeCount = 0;

        AnsiConsole.Live(Render()).Start(ctx =>
        {
            ctx.Refresh();

            while (hasMoreEdges || edgeCount < 4)
            {
                var key = Console.ReadKey(intercept: true);

                if (key.Key == ConsoleKey.Enter)
                {
                    if (buffer.Length == 0 && edgeCount >= 4)
                    {
                        hasMoreEdges = false;
                        break;
                    }

                    if (buffer.Length == 0)
                    {
                        Console.WriteLine("Please add more than 4 edges");
                        buffer.Clear();
                        continue;
                    }

                    if (int.TryParse(buffer.ToString(), out var n))   // "-" alone fails and is ignored
                    {
                        edgeCount++;
                        seenNodes.Add(n);
                        nodes.Add(n);
                        buffer.Clear();
                    }
                }
                else if (key.Key == ConsoleKey.Backspace && buffer.Length > 0)
                {
                    buffer.Length--;
                }
                else if (char.IsDigit(key.KeyChar) || (key.KeyChar == '-' && buffer.Length == 0))
                {
                    buffer.Append(key.KeyChar);
                }

                ctx.UpdateTarget(Render());
            }
        });

        Rows Render()
        {
            var table = new Table().Title("Nodes").AddColumn("#");
            for (int i = 0; i < seenNodes.Count; i++)
                table.AddRow($"{nodes[i]}");

            return new Rows(
                table,
                new Markup($"Enter an integer ([grey]Enter to add, empty Enter to finish[/]): [yellow]{Markup.Escape(buffer.ToString())}[/]▌"));
        }

        var orderedNodes = nodes.OrderBy(a => a).ToList();
        foreach (var originNode in orderedNodes)
        {
            var destinationNode = AnsiConsole.Prompt(
               new MultiSelectionPrompt<int>()
                   .Title($"Which nodes does [red]{originNode}[/] connect to?")
                   .AddChoices(orderedNodes.Except([originNode])));

            foreach (var destination in destinationNode)
            {
                if (edges.Any(e => (e.To == originNode && e.From == destination) ||
                                   (e.To == destination && e.From == originNode)))
                    continue;

                edges.Add(new Edge { From = originNode, To = destination, Weight = 1 });
            }
        }

        graph.Nodes = seenNodes.Max() + 1;
        graph.Edges = edges;

        var saveInput = AnsiConsole.Prompt(
            new SelectionPrompt<bool>().Title("Would you like to save this map?")
                                       .AddChoices(true, false));
        if (saveInput)
        {
            var name = AnsiConsole.Ask<string>("Would you like to call it?");

            foreach (var invalidCharacter in Path.GetInvalidFileNameChars())
                name = name.Replace(invalidCharacter, '_');

            if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                name += ".json";

            string newInputDirectory = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Input"));
            Directory.CreateDirectory(newInputDirectory);
            string outputPath = Path.Combine(newInputDirectory, name);

            string newJson = JsonSerializer.Serialize(graph, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(outputPath, newJson);

            AnsiConsole.MarkupLine($"[green]Map saved to:[/] {Markup.Escape(outputPath)}");
        }

        return graph;
    }

    private static List<GraphData> SelectNumberOfStartingNodes(List<GraphData> graphTargetOptions, GraphData graph)
    {
        var targets = AnsiConsole.Prompt(
                    new MultiSelectionPrompt<string>()
                        .Title("How many players would you like to consider?")
                        .DefaultValue($"{graph.Targets}")
                        .AddChoices("2", "3", "4", "5", "6"));

        foreach (var target in targets)
        {
            GraphData targetGraph = new()
            {
                Edges = graph.Edges,
                Nodes = graph.Nodes,
                Targets = byte.Parse(target)
            };

            graphTargetOptions.Add(targetGraph);
        }

        return graphTargetOptions;
    }

    private static void CalculateAndDisplayOptimizedStart(List<GraphData> graphs, int[,] distanceGraph)
    {
        List<(List<int> Nodes, double Score)> outcomes = [];

        var table = new Table()
            .AddColumn("# of Targets")
            .AddColumn("Score")
            .AddColumn("Starting Locations");

        AnsiConsole.Live(table)
            .Start(ctx =>
            {
                Thread.Sleep(1000);
                for (var idx = 0; idx < graphs.Count; idx++)
                {
                    var outcome = FindOptimizedStart(distanceGraph, graphs[idx].Nodes, graphs[idx].Targets);
                    outcomes.Add(outcome);

                    table.AddRow($"{graphs[idx].Targets}", $"{outcomes[idx].Score}", $"{string.Join(" ", outcome.Nodes)}");
                    ctx.Refresh();
                    Thread.Sleep(500);
                }
            });
    }

    private static int[,] StarterMatrix(int n)
    {
        var distanceGraph = new int[n, n];

        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                distanceGraph[i, j] = (i == j)
                    ? 0
                    : INF;

        return distanceGraph;
    }

    private static void AddEdge(int[,] distanceGraph, int n_1, int n_2)
    {
        distanceGraph[n_1, n_2] = 1;
        distanceGraph[n_2, n_1] = 1;
    }

    private static void RunFloydWarshall(int[,] distanceGraph, int nodes)
    {
        for (int k = 0; k < nodes; k++)
            for (int i = 0; i < nodes; i++)
                for (int j = 0; j < nodes; j++)
                    if (distanceGraph[i, k] < INF && distanceGraph[k, j] < INF)
                        distanceGraph[i, j] = Math.Min(distanceGraph[i, j], distanceGraph[i, k] + distanceGraph[k, j]);
    }

    public static (List<int> Nodes, double Score) FindOptimizedStart(int[,] distanceGraph, int nodes, int targets)
    {
        var allNodes = Enumerable.Range(0, nodes).ToList();
        var combinations = GetKCombinations(allNodes, targets);

        List<int> bestNodes = [];
        double bestScore = double.MaxValue;

        foreach (var combination in combinations)
        {
            // Part A: Calculate Inter-Center Separation Variance
            List<int> centerDistances = [];
            for (int i = 0; i < combination.Count; i++)
                for (int j = i + 1; j < combination.Count; j++)
                    centerDistances.Add(distanceGraph[combination[i], combination[j]]);

            double avgCenterDistance = centerDistances.Average();
            double variance = centerDistances.Average(d => Math.Pow(d - avgCenterDistance, 2));

            // Part B: Calculate Average Distance to Nearest Center
            int maxCoverageDistance = 0;
            for (int i = 0; i < nodes; i++) 
            {
                if (combination.Contains(i))
                    continue;

                int minDistanceToCenter = combination.Min(center => distanceGraph[i, center]);
                maxCoverageDistance = Math.Max(maxCoverageDistance, minDistanceToCenter);
            }

            // Fitness Score: Balance of Uniform Spacing with Optimal Coverage of Empty Spaces
            // --> Lower score is better
            double overallScore = variance + 2 * maxCoverageDistance;

            if (overallScore < bestScore)
            {
                bestScore = overallScore;
                bestNodes = combination;
            }
        }

        return (bestNodes, bestScore);
    }

    static List<List<int>> GetKCombinations(List<int> list, int length)
    {
        if (length == 1) 
            return list.Select(item => new List<int> { item }).ToList();

        List<List<int>> result = [];

        for (int i = 0; i <= list.Count - length; i++)
        {
            var subList = list.Skip(i + 1).ToList();
            var subCombinations = GetKCombinations(subList, length - 1);
            foreach (var subCombination in subCombinations)
            {
                subCombination.Insert(0, list[i]);
                result.Add(subCombination);
            }
        }

        return result;
    }

    public class GraphData
    {
        [JsonPropertyName("nodes")] public int Nodes { get; set; } = 0;
        [JsonPropertyName("edges")] public List<Edge> Edges { get; set; } = [];
        [JsonPropertyName("targets")] public int Targets { get; set; } = 0;
    }

    public class Edge
    {
        [JsonPropertyName("from")] public int From { get; set; }
        [JsonPropertyName("to")] public int To { get; set; }
        [JsonPropertyName("weight")] public int Weight { get; set; } = 1;
    }
}
