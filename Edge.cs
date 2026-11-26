using System.Text.Json.Serialization;

namespace MapSearch;

public class Edge
{
    [JsonPropertyName("from")] 
    public int From { get; set; }

    [JsonPropertyName("to")] 
    public int To { get; set; }

    [JsonPropertyName("weight")] 
    public int Weight { get; set; } = 1;
}
