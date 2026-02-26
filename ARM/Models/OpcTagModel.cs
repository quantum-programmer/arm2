using CommunityToolkit.Mvvm.ComponentModel;
using Serilog;

namespace ARM.Models;

public partial class OpcTagModel : ObservableObject
{
    [ObservableProperty]
    private string? _value;

    public string? TagName { get; set; }

    public ushort NamespaceIndex { get; set; } = 1; // Default namespace

    // Add a property to get the full NodeId string
    public string FullNodeId => $"ns={NamespaceIndex};s={TagName}";

    partial void OnValueChanged(string? oldValue, string? newValue)
    {
        Log.Information($"OpcTagModel value changed for tag '{TagName}': {oldValue} -> {newValue}");

        // Log that the property changed event is fired
        Log.Information($"Property changed event fired for tag '{TagName}', current thread: {System.Environment.CurrentManagedThreadId}");
    }
}
