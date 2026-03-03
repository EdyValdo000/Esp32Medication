using System.Collections.ObjectModel;
using System.Linq;
using Esp32Medication.Models;

namespace Esp32Medication.Pages;

public partial class HistoryPage : ContentPage
{
    ObservableCollection<HistoryEntry> HistoryItems { get; } = new();

    public HistoryPage()
    {
        InitializeComponent();

        // populate example items
        HistoryItems.Add(new HistoryEntry { Compartment = "Compartimento 1", Times = "09:30 • 18:45", IsOk = true });
        HistoryItems.Add(new HistoryEntry { Compartment = "Compartimento 1,2", Times = "16:30 • 18:15", IsOk = true });
        HistoryItems.Add(new HistoryEntry { Compartment = "Compartimento 2,3", Times = "16:35 • 18:15", IsOk = true });
        HistoryItems.Add(new HistoryEntry { Compartment = "Compartimento 2,3", Times = "16:40 • 18:15", IsOk = true });
        HistoryItems.Add(new HistoryEntry { Compartment = "Compartimento 2", Times = "16:50 • 18:15", IsOk = true });
        HistoryItems.Add(new HistoryEntry { Compartment = "Compartimento 3", Times = "16:30 • 18:15", IsOk = false });
        HistoryItems.Add(new HistoryEntry { Compartment = "Compartimento 3", Times = "21:30 • 18:45", IsOk = false });

        // bind collection
        HistoryCollection.ItemsSource = HistoryItems;

        // update stats based on collection
        UpdateStats();

        // react to collection changes
        HistoryItems.CollectionChanged += (s, e) => UpdateStats();
    }

    void UpdateStats()
    {
        var total = HistoryItems.Count;
        var ok = HistoryItems.Count(h => h.IsOk);

        var percent = total == 0 ? 0.0 : (ok * 100.0) / total;

        // update UI
        ChartCountLabel.Text = $"{ok} de {total} doses tomadas";
        ChartSummaryLabel.Text = $"{(int)percent}% dos medicamentos";
        SetPercentage(percent);
    }

    void SetPercentage(double percent)
    {
        percent = Math.Max(0, Math.Min(100, percent));
        ChartPercentage.Text = $"{(int)percent}%";
        // additional styling or animations can be added here
    }
}
