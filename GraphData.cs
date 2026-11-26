using System.Text.Json.Serialization;

namespace MapSearch;

public class GraphData
{
    [JsonPropertyName("nodes")] 
    public int Nodes { get; set; } = 0;

    [JsonPropertyName("edges")] 
    public List<Edge> Edges { get; set; } = [];

    [JsonPropertyName("targets")] 
    public int Targets { get; set; } = 0;
}
