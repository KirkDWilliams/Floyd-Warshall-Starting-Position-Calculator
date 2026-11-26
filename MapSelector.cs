using Spectre.Console;
using System.Text;
using System.Text.Json;

namespace MapSearch;

public class MapSelector
{
    public static List<GraphData> GetMap(string? mapType)
    {
        GraphData graph = new();

        switch (mapType)
        {
            case Constants.PreloadedMap:
                graph = GetPreloadedMap();
                break;

            case Constants.CreateMap:
                graph = CreateMap();
                break;
        }

        return SelectNumberOfStartingNodes(graph);
    }

    private static GraphData GetPreloadedMap()
    {
        string inputDirectory = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Input"));
        string[] maps = Directory.GetFiles(inputDirectory);

        var map = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Which loaded map would you like to run?")
                .AddChoices(maps));

        string json = File.ReadAllText(maps[maps.IndexOf(map)]);

        return JsonSerializer.Deserialize<GraphData>(json)!;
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

                edges.Add(new Edge
                {
                    From = originNode,
                    To = destination,
                    Weight = 1
                });
            }
        }

        graph.Nodes = seenNodes.Max() + 1;
        graph.Edges = edges;

        var saveInput = AnsiConsole.Prompt(
            new SelectionPrompt<bool>()
                .Title("Would you like to save this map?")
                .AddChoices(true, false));

        if (saveInput)
            SaveMap(graph);

        return graph;
    }

    private static void SaveMap(GraphData graph)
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

    private static List<GraphData> SelectNumberOfStartingNodes(GraphData graph)
    {
        List<GraphData> graphsPerTarget = [];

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

            graphsPerTarget.Add(targetGraph);
        }

        return graphsPerTarget;
    }
}