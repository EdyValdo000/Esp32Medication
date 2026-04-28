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
        UpdateConnectionStatus();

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
        try
        {
            for (int i = 1; i <= 3; i++)
            {
                string savedName = Preferences.Get($"CompartmentName_{i}", $"Compartimento {i}");
                _compartmentNames[i] = savedName;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao carregar nomes: {ex.Message}");
        }
    }

    private string ConverterNumeroParaNome(string compartmentNumbers)
    {
        if (string.IsNullOrWhiteSpace(compartmentNumbers))
            return "Nenhum compartimento";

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
                names.Add($"Compartimento {part.Trim()}");
            }
        }

        return string.Join(", ", names);
    }

    private void AtualizarHistorico()
    {
        try
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                _displayHistory.Clear();

                // Ordenar histórico do mais recente para o mais antigo
                var sortedHistory = AlarmService.History
                    .OrderByDescending(h => h.Times)
                    .ToList();

                foreach (var item in sortedHistory)
                {
                    _displayHistory.Add(new HistoryItemDisplay
                    {
                        Compartment = ConverterNumeroParaNome(item.Compartment),
                        Times = FormatTimeString(item.Times),
                        IsOk = item.IsOk,
                        OriginalCompartment = item.Compartment,
                        OriginalTimes = item.Times,
                        OriginalIsOk = item.IsOk
                    });
                }

                UpdateStats();
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar histórico: {ex.Message}");
        }
    }

    private string FormatTimeString(string times)
    {
        // Tenta formatar string de tempo para um formato mais amigável
        try
        {
            if (DateTime.TryParse(times, out DateTime dateTime))
            {
                return dateTime.ToString("dd/MM/yyyy HH:mm");
            }
            return times;
        }
        catch
        {
            return times;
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
        try
        {
            bool isConnected = AlarmService.IsConnected;

            if (isConnected)
            {
                StatusLabel.Text = "Sincronizado com o dispositivo";
                StatusLabel.TextColor = (Color)Application.Current.Resources["Secondary"];
                ConnectionStatus.Text = "Online";
                ConnectionStatus.TextColor = (Color)Application.Current.Resources["Secondary"];
                ConnectionStatusDot.BackgroundColor = (Color)Application.Current.Resources["Secondary"];

                if (Application.Current?.Resources.TryGetValue("Primary", out var primaryColor) == true &&
                    primaryColor is Color primary)
                {
                    ChartContainer.BackgroundColor = primary;
                }
            }
            else
            {
                StatusLabel.Text = "Desconectado - Toque para sincronizar";
                StatusLabel.TextColor = (Color)Application.Current.Resources["Danger"];
                ConnectionStatus.Text = "Offline";
                ConnectionStatus.TextColor = (Color)Application.Current.Resources["Danger"];
                ConnectionStatusDot.BackgroundColor = (Color)Application.Current.Resources["Danger"];

                if (Application.Current?.Resources.TryGetValue("SurfaceVariant", out var surfaceVariant) == true &&
                    surfaceVariant is Color surface)
                {
                    ChartContainer.BackgroundColor = surface;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar status: {ex.Message}");
        }
    }

    private void UpdateStats()
    {
        try
        {
            var total = _displayHistory.Count;
            var ok = _displayHistory.Count(h => h.IsOk);
            var percent = total == 0 ? 0 : (int)Math.Round((ok * 100.0 / total));

            ChartCountLabel.Text = $"{ok} de {total} doses";
            ChartSummaryLabel.Text = $"{percent}% de adesão";
            ChartPercentage.Text = $"{percent}%";

            UpdateChartColor(percent);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar stats: {ex.Message}");
        }
    }

    private void UpdateChartColor(int percent)
    {
        Color chartColor;

        if (percent >= 80)
        {
            chartColor = (Color)Application.Current.Resources["ServoActive"];
        }
        else if (percent >= 50)
        {
            chartColor = (Color)Application.Current.Resources["Warning"];
        }
        else
        {
            chartColor = (Color)Application.Current.Resources["Danger"];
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
            MainThread.BeginInvokeOnMainThread(() =>
            {
                AtualizarHistorico();
                UpdateConnectionStatus();
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao carregar histórico: {ex.Message}");
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        if (_isRefreshing) return;
        _isRefreshing = true;

        try
        {
            // Desabilitar botão durante refresh
            RefreshButton.IsEnabled = false;

            // Mostrar feedback visual
            StatusLabel.Text = "Sincronizando...";
            StatusLabel.TextColor = (Color)Application.Current.Resources["Secondary"];

            if (!AlarmService.IsConnected)
            {
                bool connect = await DisplayAlert("Desconectado",
                    "Conectar ao dispositivo para sincronizar o histórico?",
                    "Sim, conectar", "Agora não");

                if (connect)
                {
                    bool connected = await AlarmService.ConnectAsync();
                    if (connected)
                    {
                        await LoadHistorySafelyAsync();
                        await DisplayAlert("Sucesso",
                            $"Histórico sincronizado!\n{_displayHistory.Count} registro(s) encontrado(s)",
                            "OK");
                    }
                    else
                    {
                        await DisplayAlert("Erro",
                            "Não foi possível conectar ao dispositivo. Verifique o IP nas configurações.",
                            "OK");
                    }
                }
                return;
            }

            // Sincronizar histórico
            await AlarmService.LoadHistoryAsync();

            // Recarregar nomes e atualizar display
            CarregarNomesCompartimentos();
            AtualizarHistorico();

            await DisplayAlert("Sucesso",
                $"Histórico atualizado!\n{_displayHistory.Count} registro(s) encontrado(s)",
                "OK");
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
            UpdateConnectionStatus();
        }
    }

    private async void OnRefresh(object sender, EventArgs e)
    {
        OnRefreshClicked(sender, e);
        if (sender is RefreshView refreshView)
        {
            refreshView.IsRefreshing = false;
        }
    }

    private async void OnHistoryItemTapped(object sender, TappedEventArgs e)
    {
        try
        {
            if (e.Parameter is HistoryItemDisplay item)
            {
                string status = item.IsOk ? "✅ Tomado corretamente" : "❌ Não tomado";
                string message = $"💊 {item.Compartment}\n\n⏰ {item.Times}\n\n📊 Status: {status}";

                await DisplayAlert("Detalhes do Registro", message, "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao exibir detalhes: {ex.Message}");
        }
    }
}

// Modelo auxiliar para exibição na CollectionView
public class HistoryItemDisplay
{
    public string Compartment { get; set; } = string.Empty;
    public string Times { get; set; } = string.Empty;
    public bool IsOk { get; set; }

    // Campos originais (mantidos para referência)
    public string OriginalCompartment { get; set; } = string.Empty;
    public string OriginalTimes { get; set; } = string.Empty;
    public bool OriginalIsOk { get; set; }
}