using Spectre.Console;

namespace MapSearch;

public class OptimizedStart()
{
    public static bool Run()
    {
        List<GraphData> mapsPerTarget = SelectMap();
        var nodesPerMap = mapsPerTarget[0].Nodes;
        var edgesPerMap = mapsPerTarget[0].Edges;

        int[,] distanceGraph = StarterMatrix(nodesPerMap);

        foreach (var edge in edgesPerMap)
            AddEdge(distanceGraph, edge);

        RunFloydWarshall(distanceGraph, nodesPerMap);
        CalculateAndDisplayOptimizedStart(mapsPerTarget, distanceGraph);

        var response = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Would you like to continue using the application or exit?")
                .AddChoices("continue", "exit")
                .DefaultValue("exit"));

        return response.Equals("continue");
    }

    private static List<GraphData> SelectMap()
    {
        AnsiConsole.Write(
            new Table()
                .AddColumn("[bold yellow]Floyd-Warshall[/]")
                .DoubleBorder()
                .AddRow("[blue]Starting Position Calculator[/]"));

        AnsiConsole.MarkupLine("");
        Thread.Sleep(1500);

        var mapType = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("How would you like to proceed?")
                .AddChoices(
                    Constants.PreloadedMap,
                    Constants.CreateMap));

        return MapSelector.GetMap(mapType);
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
                    : Constants.INF;

        return distanceGraph;
    }

    private static void AddEdge(int[,] distanceGraph, Edge edge)
    {
        distanceGraph[edge.From, edge.To] = edge.Weight;
        distanceGraph[edge.To, edge.From] = edge.Weight;
    }

    private static void RunFloydWarshall(int[,] distanceGraph, int nodes)
    {
        for (int k = 0; k < nodes; k++)
            for (int i = 0; i < nodes; i++)
                for (int j = 0; j < nodes; j++)
                    if (distanceGraph[i, k] < Constants.INF && distanceGraph[k, j] < Constants.INF)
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
}
