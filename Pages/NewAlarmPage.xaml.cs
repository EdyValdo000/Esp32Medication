using Esp32Medication.Models;
using Esp32Medication.Services;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Esp32Medication.Pages;

public partial class NewAlarmPage : ContentPage
{
    private Alarm? _editingAlarm;
    private HashSet<int> _selectedCompartments = new();
    private Dictionary<int, string> _compartmentNames = new()
    {
        { 1, "Comp. 1" },
        { 2, "Comp. 2" },
        { 3, "Comp. 3" }
    };

    public NewAlarmPage(Alarm? alarm = null)
    {
        InitializeComponent();

        _editingAlarm = alarm;

        // Configurar título
        Title = alarm == null ? "Novo Alarme" : "Editar Alarme";

        // Carregar nomes salvos dos compartimentos
        LoadCompartmentNames();

        if (alarm != null)
        {
            // Carregar dados do alarme existente
            TimePicker.Time = alarm.Time;

            // Processar compartimentos - ainda usa números (1,2,3)
            if (!string.IsNullOrWhiteSpace(alarm.Compartment))
            {
                var parts = alarm.Compartment.Split(',');
                foreach (var part in parts)
                {
                    if (int.TryParse(part.Trim(), out int comp))
                    {
                        _selectedCompartments.Add(comp);
                    }
                }
            }

            DeleteButton.IsVisible = true;
        }
        else
        {
            // Valor padrão para novo alarme
            TimePicker.Time = new TimeSpan(8, 30, 0);
        }

        // Atualizar UI
        UpdateTimeDisplay();
        UpdateCompartmentSelection();
        UpdateConnectionStatus();

        // Inscrever-se em eventos
        AlarmService.ConnectionChanged += OnConnectionChanged;

        // Atualizar quando o TimePicker mudar
        TimePicker.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(TimePicker.Time))
                UpdateTimeDisplay();
        };
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        AlarmService.ConnectionChanged -= OnConnectionChanged;
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(UpdateConnectionStatus);
    }

    private void LoadCompartmentNames()
    {
        // Carregar nomes salvos das preferências
        for (int i = 1; i <= 3; i++)
        {
            string savedName = Preferences.Get($"CompartmentName_{i}", $"Comp. {i}");
            _compartmentNames[i] = savedName;
        }
    }

    private void SaveCompartmentName(int compartment, string name)
    {
        _compartmentNames[compartment] = name;
        Preferences.Set($"CompartmentName_{compartment}", name);
    }

    private void UpdateTimeDisplay()
    {
        if (TimePicker.Time.HasValue)
        {
            var time = TimePicker.Time.Value;
            HourLabel.Text = time.Hours.ToString("D2");
            MinuteLabel.Text = time.Minutes.ToString("D2");
        }
    }

    private void UpdateCompartmentSelection()
    {
        // Atualizar textos dos labels com nomes personalizados
        Comp1Label.Text = _compartmentNames[1];
        Comp2Label.Text = _compartmentNames[2];
        Comp3Label.Text = _compartmentNames[3];

        // Atualizar texto do indicador com nomes personalizados
        if (_selectedCompartments.Count == 0)
        {
            SelectionIndicator.Text = "Nenhum compartimento selecionado";
        }
        else if (_selectedCompartments.Count == 1)
        {
            int comp = _selectedCompartments.First();
            SelectionIndicator.Text = $"Compartimento selecionado: {_compartmentNames[comp]}";
        }
        else
        {
            var comps = string.Join(", ", _selectedCompartments.OrderBy(c => c).Select(c => _compartmentNames[c]));
            SelectionIndicator.Text = $"Compartimentos selecionados: {comps}";
        }

        // O Entry oculto continua guardando os números (1,2,3) separados por vírgula
        // Isso é o que vai ser enviado para o ESP32
        CompartmentEntry.Text = _selectedCompartments.Count > 0
            ? string.Join(",", _selectedCompartments.OrderBy(c => c))
            : "";

        // Atualizar aparência dos botões
        UpdateCompartmentButton(Comp1Btn, Comp1Icon, Comp1Label, 1);
        UpdateCompartmentButton(Comp2Btn, Comp2Icon, Comp2Label, 2);
        UpdateCompartmentButton(Comp3Btn, Comp3Icon, Comp3Label, 3);
    }

    private void UpdateCompartmentButton(Border btn, Label icon, Label label, int compNumber)
    {
        bool isSelected = _selectedCompartments.Contains(compNumber);

        // Buscar cores dos recursos
        if (Application.Current.Resources.TryGetValue("Primary", out var primaryObj) &&
            Application.Current.Resources.TryGetValue("SurfaceVariant", out var surfaceVariantObj) &&
            Application.Current.Resources.TryGetValue("Background", out var backgroundObj) &&
            Application.Current.Resources.TryGetValue("TextSecondary", out var textSecondaryObj))
        {
            var primary = (Color)primaryObj;
            var surfaceVariant = (Color)surfaceVariantObj;
            var background = (Color)backgroundObj;
            var textSecondary = (Color)textSecondaryObj;

            if (isSelected)
            {
                btn.BackgroundColor = surfaceVariant;
                btn.Stroke = primary;
                btn.StrokeThickness = 2;
                icon.TextColor = primary;
                label.TextColor = primary;
            }
            else
            {
                btn.BackgroundColor = background;
                btn.Stroke = Colors.Transparent;
                btn.StrokeThickness = 0;
                icon.TextColor = textSecondary;
                label.TextColor = textSecondary;
            }
        }
    }

    private void UpdateConnectionStatus()
    {
        bool isConnected = AlarmService.IsConnected;

        if (Application.Current.Resources.TryGetValue("Secondary", out var secondaryObj) &&
            Application.Current.Resources.TryGetValue("Danger", out var dangerObj))
        {
            var secondary = (Color)secondaryObj;
            var danger = (Color)dangerObj;

            if (isConnected)
            {
                ConnectionStatus.Text = "Conectado";
                ConnectionStatus.TextColor = secondary;
                ConnectionStatusDot.BackgroundColor = secondary;

                var deviceLabel = this.FindByName<Label>("DeviceStatusText");
                if (deviceLabel != null)
                {
                    deviceLabel.Text = "Conectado ao ESP32";
                    deviceLabel.TextColor = secondary;
                }

                var connectBtnLabel = this.FindByName<Label>("ConnectButtonText");
                if (connectBtnLabel != null)
                {
                    connectBtnLabel.Text = "DESCONECTAR";
                }

                Overlay.IsVisible = false;
            }
            else
            {
                ConnectionStatus.Text = "Desconectado";
                ConnectionStatus.TextColor = danger;
                ConnectionStatusDot.BackgroundColor = danger;

                var deviceLabel = this.FindByName<Label>("DeviceStatusText");
                if (deviceLabel != null)
                {
                    deviceLabel.Text = "Desconectado";
                    deviceLabel.TextColor = danger;
                }

                var connectBtnLabel = this.FindByName<Label>("ConnectButtonText");
                if (connectBtnLabel != null)
                {
                    connectBtnLabel.Text = "CONECTAR";
                }

                Overlay.IsVisible = true;
            }
        }
    }

    private void OnCompartmentTapped(object sender, TappedEventArgs e)
    {
        // Obter o parâmetro do comando
        if (e.Parameter is string param && int.TryParse(param, out int compartment))
        {
            ToggleCompartment(compartment);
        }
    }

    private async void OnCompartmentLabelTapped(object sender, TappedEventArgs e)
    {
        // Obter o compartimento do parâmetro
        if (e.Parameter is string param && int.TryParse(param, out int compartment))
        {
            string currentName = _compartmentNames[compartment];

            string result = await DisplayPromptAsync(
                $"Editar Compartimento {compartment}",
                "Digite o novo nome do compartimento:",
                keyboard: Keyboard.Default,
                initialValue: currentName,
                maxLength: 30,
                accept: "Salvar",
                cancel: "Cancelar");

            if (!string.IsNullOrWhiteSpace(result))
            {
                // Salvar o novo nome
                SaveCompartmentName(compartment, result.Trim());

                // Atualizar a UI
                UpdateCompartmentSelection();

                // Mostrar feedback
                await DisplayAlertAsync("Sucesso", $"Compartimento renomeado para: {result.Trim()}", "OK");
            }
        }
    }

    private void ToggleCompartment(int compartment)
    {
        if (_selectedCompartments.Contains(compartment))
            _selectedCompartments.Remove(compartment);
        else
            _selectedCompartments.Add(compartment);

        UpdateCompartmentSelection();
    }

    private async void OnHourBoxTapped(object sender, TappedEventArgs e)
    {
        int currentHour = TimePicker.Time.HasValue ? TimePicker.Time.Value.Hours : 8;

        var result = await DisplayPromptAsync("Selecionar Hora",
                                             "Digite a hora (0-23):",
                                             keyboard: Keyboard.Numeric,
                                             initialValue: currentHour.ToString(),
                                             maxLength: 2);

        if (!string.IsNullOrWhiteSpace(result) && int.TryParse(result, out int hour) && hour >= 0 && hour <= 23)
        {
            var currentMinutes = TimePicker.Time.HasValue ? TimePicker.Time.Value.Minutes : 30;
            TimePicker.Time = new TimeSpan(hour, currentMinutes, 0);
        }
    }

    private async void OnMinuteBoxTapped(object sender, TappedEventArgs e)
    {
        int currentMinute = TimePicker.Time.HasValue ? TimePicker.Time.Value.Minutes : 30;

        var result = await DisplayPromptAsync("Selecionar Minuto",
                                             "Digite o minuto (0-59):",
                                             keyboard: Keyboard.Numeric,
                                             initialValue: currentMinute.ToString("D2"),
                                             maxLength: 2);

        if (!string.IsNullOrWhiteSpace(result) && int.TryParse(result, out int minute) && minute >= 0 && minute <= 59)
        {
            var currentHour = TimePicker.Time.HasValue ? TimePicker.Time.Value.Hours : 8;
            TimePicker.Time = new TimeSpan(currentHour, minute, 0);
        }
    }

    private async void OnSaveTapped(object sender, TappedEventArgs e)
    {
        // Validar seleção
        if (_selectedCompartments.Count == 0)
        {
            await DisplayAlertAsync("Erro", "Selecione pelo menos um compartimento.", "OK");
            return;
        }

        if (!TimePicker.Time.HasValue)
        {
            await DisplayAlertAsync("Erro", "Selecione um horário válido.", "OK");
            return;
        }

        if (!AlarmService.IsConnected)
        {
            var confirm = await DisplayAlertAsync("Aviso",
                                            "Dispositivo não está conectado. Deseja salvar mesmo assim?",
                                            "Sim", "Não");
            if (!confirm) return;
        }

        // Criar ou atualizar alarme
        // IMPORTANTE: Compartment continua guardando os números (ex: "1,2,3")
        // Isso é o que será enviado para o ESP32
        var alarm = new Alarm
        {
            Id = _editingAlarm?.Id ?? 0,
            Time = TimePicker.Time.Value,
            Compartment = CompartmentEntry.Text  // Isso contém "1,2,3" ou "1", etc.
        };

        try
        {
            if (_editingAlarm != null)
            {
                await AlarmService.UpdateAlarmAsync(alarm);
                await DisplayAlertAsync("Sucesso", "Alarme atualizado com sucesso!", "OK");
            }
            else
            {
                await AlarmService.AddAlarmAsync(alarm);
                await DisplayAlertAsync("Sucesso", "Alarme criado com sucesso!", "OK");
            }

            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", $"Falha ao salvar alarme: {ex.Message}", "OK");
        }
    }

    private async void OnCancelTapped(object sender, TappedEventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnDeleteTapped(object sender, TappedEventArgs e)
    {
        if (_editingAlarm == null) return;

        var confirm = await DisplayAlertAsync("Confirmar exclusão",
                                        "Tem certeza que deseja excluir este alarme?",
                                        "Sim", "Não");

        if (confirm)
        {
            try
            {
                await AlarmService.DeleteAlarmAsync(_editingAlarm.Id);
                await DisplayAlertAsync("Sucesso", "Alarme excluído com sucesso!", "OK");
                await Navigation.PopAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Erro", $"Falha ao excluir alarme: {ex.Message}", "OK");
            }
        }
    }

    // Método adicional para testar buzzer (opcional)
    private async void OnTestBuzzerTapped(object sender, TappedEventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await DisplayAlertAsync("Erro", "Dispositivo não conectado", "OK");
            return;
        }

        try
        {
            await AlarmService.TriggerBuzzerAsync();
            await DisplayAlertAsync("Sucesso", "Comando enviado ao dispositivo", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", $"Falha ao acionar buzzer: {ex.Message}", "OK");
        }
    }
}