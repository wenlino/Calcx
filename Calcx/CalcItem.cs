using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace Calcx;

public class CalcItem
{
    public string? Text { get; set; }
    public double Value { get; set; }

    public bool IsError { get; set; }

    public override string ToString()
    {
        return IsError ? $"{Text} = Error" : $"{Text} = {Value}";
    }
}

[AsObservableValue]
public partial class CalcCore
{
    public ObservableCollection<CalcItem> Items { get; set; } = [];
    public double WindowWidth { get; set; }
    public double WindowHeight { get; set; }
    public bool IsTopmost { get; set; }
    public double MaxInputHeight { get; set; }
    public bool ShowCodeInput { get; set; }
    public string CodeText { get; set; } = "";
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(CalcItem))]
[JsonSerializable(typeof(CalcCore))]
public partial class CalcCoreJsonSerializerContext : JsonSerializerContext
{
}