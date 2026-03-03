using Esp32Medication.Models;
using Esp32Medication.Services;

namespace Esp32Medication.Pages;

public partial class HistoryPage : ContentPage
{
    public HistoryPage()
    {
        InitializeComponent();

        // Configurar CollectionView
        HistoryCollection.ItemsSource = AlarmService.History;

        // Inscrever-se em eventos
        AlarmService.History.CollectionChanged += (s, e) => UpdateStats();
        AlarmService.ConnectionChanged += OnConnectionChanged;

        // Atualizar estatísticas iniciais
        UpdateStats();
        UpdateConnectionStatus();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Sincronizar histórico se estiver conectado
        if (AlarmService.IsConnected)
        {
            _ = AlarmService.LoadHistoryAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        AlarmService.ConnectionChanged -= OnConnectionChanged;
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateConnectionStatus();

            if (isConnected)
            {
                _ = AlarmService.LoadHistoryAsync();
            }
        });
    }

    private void UpdateConnectionStatus()
    {
        // Usar cor primária quando conectado
        if (AlarmService.IsConnected)
        {
            // Buscar cor primária dos recursos
            if (Application.Current?.Resources.TryGetValue("Primary", out var primaryColor) == true &&
                primaryColor is Color primary)
            {
                ChartContainer.BackgroundColor = primary;
            }
            else
            {
                ChartContainer.BackgroundColor = Colors.Green; // fallback
            }
        }
        else
        {
            ChartContainer.BackgroundColor = (Color)Application.Current?.Resources["SurfaceVariant"];
        }
    }

    private void UpdateStats()
    {
        var total = AlarmService.History.Count;
        var ok = AlarmService.History.Count(h => h.IsOk);
        var percent = total == 0 ? 0 : (ok * 100 / total);

        ChartCountLabel.Text = $"{ok} de {total} doses tomadas";
        ChartSummaryLabel.Text = $"{percent}% dos medicamentos";
        ChartPercentage.Text = $"{percent}%";

        // Atualizar cor do círculo baseada na percentagem
        UpdateChartColor(percent);
    }

    private void UpdateChartColor(int percent)
    {
        Color chartColor;

        if (percent >= 80)
        {
            // Ótimo - usar cor primária
            if (Application.Current?.Resources.TryGetValue("Primary", out var primaryColor) == true &&
                primaryColor is Color primary)
            {
                chartColor = primary;
            }
            else
            {
                chartColor = Colors.Green;
            }
        }
        else if (percent >= 50)
        {
            // Médio - usar cor de aviso
            if (Application.Current?.Resources.TryGetValue("Warning", out var warningColor) == true &&
                warningColor is Color warning)
            {
                chartColor = warning;
            }
            else
            {
                chartColor = Colors.Orange;
            }
        }
        else
        {
            // Baixo - usar cor de perigo
            if (Application.Current?.Resources.TryGetValue("Danger", out var dangerColor) == true &&
                dangerColor is Color danger)
            {
                chartColor = danger;
            }
            else
            {
                chartColor = Colors.Red;
            }
        }

        // Aplicar cor ao círculo central - encontrar o Border dentro do Grid
        if (ChartContainer.Content is Grid grid)
        {
            // O primeiro filho do Grid é o Border que queremos
            if (grid.Children.FirstOrDefault() is Border innerBorder)
            {
                innerBorder.BackgroundColor = chartColor;
            }
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            var connect = await DisplayAlertAsync("Desconectado",
                "Conectar ao dispositivo para sincronizar histórico?",
                "Sim", "Não");

            if (connect)
            {
                await AlarmService.ConnectAsync();
            }
            return;
        }

        await AlarmService.LoadHistoryAsync();
        await DisplayAlertAsync("Sucesso", "Histórico atualizado!", "OK");
    }
}