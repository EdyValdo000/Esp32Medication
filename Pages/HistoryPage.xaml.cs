using Esp32Medication.Models;
using Esp32Medication.Services;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace Esp32Medication.Pages;

public partial class HistoryPage : ContentPage
{
    private bool _isRefreshing = false;
    private Dictionary<int, string> _compartmentNames = new();
    private ObservableCollection<HistoryItemDisplay> _displayHistory = new();

    public HistoryPage()
    {
        InitializeComponent();

        CarregarNomesCompartimentos();

        // Configurar CollectionView com os dados convertidos
        HistoryCollection.ItemsSource = _displayHistory;

        // Inscrever-se em eventos
        AlarmService.History.CollectionChanged += (s, e) => AtualizarHistorico();
        AlarmService.ConnectionChanged += OnConnectionChanged;

        // Atualizar estatísticas iniciais
        AtualizarHistorico();
        UpdateConnectionStatus();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Recarregar nomes e atualizar display quando a página aparece
        CarregarNomesCompartimentos();
        AtualizarHistorico();

        // Sincronizar histórico se estiver conectado
        if (AlarmService.IsConnected)
        {
            _ = LoadHistorySafelyAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        AlarmService.ConnectionChanged -= OnConnectionChanged;
    }

    private void CarregarNomesCompartimentos()
    {
        // Carregar nomes salvos dos compartimentos
        for (int i = 1; i <= 3; i++)
        {
            string savedName = Preferences.Get($"CompartmentName_{i}", $"Comp. {i}");
            _compartmentNames[i] = savedName;
        }
    }

    private string ConverterNumeroParaNome(string compartmentNumbers)
    {
        if (string.IsNullOrWhiteSpace(compartmentNumbers))
            return "Nenhum";

        var parts = compartmentNumbers.Split(',');
        var names = new List<string>();

        foreach (var part in parts)
        {
            if (int.TryParse(part.Trim(), out int compNumber) && _compartmentNames.ContainsKey(compNumber))
            {
                names.Add(_compartmentNames[compNumber]);
            }
            else
            {
                names.Add($"Comp. {part.Trim()}");
            }
        }

        return string.Join(", ", names);
    }

    private void AtualizarHistorico()
    {
        try
        {
            // Limpar e recriar a lista com nomes convertidos
            _displayHistory.Clear();

            foreach (var item in AlarmService.History)
            {
                _displayHistory.Add(new HistoryItemDisplay
                {
                    Compartment = ConverterNumeroParaNome(item.Compartment),
                    Times = item.Times,
                    IsOk = item.IsOk,
                    OriginalCompartment = item.Compartment,
                    OriginalTimes = item.Times,
                    OriginalIsOk = item.IsOk
                });
            }

            UpdateStats();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar histórico: {ex.Message}");
        }
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateConnectionStatus();

            if (isConnected)
            {
                _ = LoadHistorySafelyAsync();
            }
        });
    }

    private void UpdateConnectionStatus()
    {
        if (AlarmService.IsConnected)
        {
            if (Application.Current?.Resources.TryGetValue("Primary", out var primaryColor) == true &&
                primaryColor is Color primary)
            {
                ChartContainer.BackgroundColor = primary;
            }
            else
            {
                ChartContainer.BackgroundColor = Colors.Green;
            }
        }
        else
        {
            if (Application.Current?.Resources.TryGetValue("SurfaceVariant", out var surfaceVariant) == true &&
                surfaceVariant is Color surface)
            {
                ChartContainer.BackgroundColor = surface;
            }
            else
            {
                ChartContainer.BackgroundColor = Colors.Gray;
            }
        }
    }

    private void UpdateStats()
    {
        var total = _displayHistory.Count;
        var ok = _displayHistory.Count(h => h.IsOk);
        var percent = total == 0 ? 0 : (ok * 100 / total);

        ChartCountLabel.Text = $"{ok} de {total} doses tomadas";
        ChartSummaryLabel.Text = $"{percent}% dos medicamentos";
        ChartPercentage.Text = $"{percent}%";

        UpdateChartColor(percent);
    }

    private void UpdateChartColor(int percent)
    {
        Color chartColor;

        if (percent >= 80)
        {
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

        try
        {
            var innerCircle = this.FindByName<Border>("InnerCircle");
            if (innerCircle != null)
            {
                innerCircle.BackgroundColor = chartColor;
            }
        }
        catch
        {
            // Ignorar erros na atualização da cor
        }
    }

    private async Task LoadHistorySafelyAsync()
    {
        try
        {
            await AlarmService.LoadHistoryAsync();
            // Após carregar, atualizar o display com os nomes
            MainThread.BeginInvokeOnMainThread(() =>
            {
                AtualizarHistorico();
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao carregar histórico: {ex.Message}");
            // Não mostrar alerta aqui para não incomodar o usuário
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        // Evitar múltiplos refresh simultâneos
        if (_isRefreshing) return;

        _isRefreshing = true;

        try
        {
            if (!AlarmService.IsConnected)
            {
                bool connect = await DisplayAlert("Desconectado",
                    "Conectar ao dispositivo para sincronizar histórico?",
                    "Sim", "Não");

                if (connect)
                {
                    bool connected = await AlarmService.ConnectAsync();
                    if (connected)
                    {
                        await AlarmService.LoadHistoryAsync();
                        // Recarregar nomes e atualizar display
                        CarregarNomesCompartimentos();
                        AtualizarHistorico();
                        await DisplayAlert("Sucesso", "Histórico atualizado!", "OK");
                    }
                    else
                    {
                        await DisplayAlert("Erro", "Não foi possível conectar ao dispositivo", "OK");
                    }
                }
                return;
            }

            // Mostrar indicador de carregamento
            RefreshButton.IsEnabled = false;

            await AlarmService.LoadHistoryAsync();

            // Recarregar nomes (caso tenham sido alterados) e atualizar display
            CarregarNomesCompartimentos();
            AtualizarHistorico();

            await DisplayAlert("Sucesso", "Histórico atualizado!", "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro no refresh: {ex.Message}");
            await DisplayAlert("Erro", $"Falha ao atualizar histórico: {ex.Message}", "OK");
        }
        finally
        {
            RefreshButton.IsEnabled = true;
            _isRefreshing = false;
        }
    }
}

// Modelo auxiliar para exibição na CollectionView
public class HistoryItemDisplay
{
    public string Compartment { get; set; } = string.Empty;  // Nomes para exibição
    public string Times { get; set; } = string.Empty;
    public bool IsOk { get; set; }

    // Campos originais (mantidos para referência)
    public string OriginalCompartment { get; set; } = string.Empty;
    public string OriginalTimes { get; set; } = string.Empty;
    public bool OriginalIsOk { get; set; }
}