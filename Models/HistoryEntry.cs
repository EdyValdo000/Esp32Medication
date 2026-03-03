namespace Esp32Medication.Models;

public class HistoryEntry
{
    public int AlarmId { get; set; }
    public string Compartment { get; set; } = string.Empty;
    public DateTime DateTime { get; set; }
    public bool IsOk { get; set; }
}