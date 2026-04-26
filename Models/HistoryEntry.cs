namespace Esp32Medication.Models;

public class HistoryEntry
{
    public Guid Id { get; set; }
    public int AlarmId { get; set; }
    public string Compartment { get; set; } = string.Empty;
    public DateTime DateTime { get; set; }
    public bool IsOk { get; set; }

    // Propriedade calculada para exibir apenas a hora no formato HH:mm
    public string Times => DateTime.ToString("HH:mm");

    // Propriedade calculada para exibir a data completa
    public string DateFormatted => DateTime.ToString("dd/MM/yyyy");
}