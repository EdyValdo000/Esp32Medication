namespace Esp32Medication.Models;

public class HistoryEntry
{
    public string Compartment { get; set; } = string.Empty;
    public string Times { get; set; } = string.Empty;
    public bool IsOk { get; set; }
}
