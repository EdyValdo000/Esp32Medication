using System;
using System.Collections.Generic;
using System.Linq;
using Esp32Medication.Models;
using Esp32Medication.Services;
using Microsoft.Maui.Controls;

namespace Esp32Medication.Pages;

public partial class NewAlarmPage : ContentPage
{
    private Alarm? _editingAlarm;
    private HashSet<int> _selectedCompartments = new();
    private bool _isConnected = true;
    private bool _isSelectingHour = false;
    private bool _isSelectingMinute = false;

    // Cores dos recursos
    private Color _primaryColor => (Color)Application.Current.Resources["Primary"];
    private Color _surfaceVariant => (Color)Application.Current.Resources["SurfaceVariant"];
    private Color _background => (Color)Application.Current.Resources["Background"];
    private Color _textSecondary => (Color)Application.Current.Resources["TextSecondary"];
    private Color _textPrimary => (Color)Application.Current.Resources["TextPrimary"];

    public NewAlarmPage(Alarm? alarm = null)
    {
        InitializeComponent();

        // Configurar estado inicial
        _editingAlarm = alarm;

        if (alarm != null)
        {
            // Editando alarme existente
            Title = "Editar Alarme";

            // Configurar hora
            TimePicker.Time = alarm.Time;

            // Configurar compartimentos baseado na string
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

            // active/inactive removed
            DeleteButton.IsVisible = true;
        }
        else
        {
            // Novo alarme - valor padrão
            TimePicker.Time = new TimeSpan(8, 30, 0);
            // active/inactive removed
        }

        // Atualizar display
        UpdateTimeDisplay();
        UpdateCompartmentSelection();
        UpdateConnectionStatus();

        // Eventos do TimePicker
        TimePicker.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(TimePicker.Time))
                UpdateTimeDisplay();
        };
    }

    private void UpdateTimeDisplay()
    {
        var time = TimePicker.Time ?? TimeSpan.Zero;
        HourLabel.Text = time.Hours.ToString("D2");
        MinuteLabel.Text = time.Minutes.ToString("D2");
    }

    private void UpdateCompartmentSelection()
    {
        // Atualizar texto do indicador
        if (_selectedCompartments.Count == 0)
        {
            SelectionIndicator.Text = "Nenhum compartimento selecionado";
        }
        else if (_selectedCompartments.Count == 1)
        {
            SelectionIndicator.Text = $"Compartimento selecionado: {_selectedCompartments.First()}";
        }
        else
        {
            var comps = string.Join(", ", _selectedCompartments.OrderBy(c => c));
            SelectionIndicator.Text = $"Compartimentos selecionados: {comps}";
        }

        // Atualizar Entry oculto
        CompartmentEntry.Text = _selectedCompartments.Count > 0
            ? string.Join(",", _selectedCompartments.OrderBy(c => c))
            : "";

        // Atualizar aparência dos botões de compartimento
        UpdateCompartmentAppearance(Comp1Btn, Comp1Icon, Comp1Label, 1);
        UpdateCompartmentAppearance(Comp2Btn, Comp2Icon, Comp2Label, 2);
        UpdateCompartmentAppearance(Comp3Btn, Comp3Icon, Comp3Label, 3);
    }

    private void UpdateCompartmentAppearance(Border btn, Label icon, Label label, int compNumber)
    {
        bool isSelected = _selectedCompartments.Contains(compNumber);

        if (isSelected)
        {
            btn.BackgroundColor = _surfaceVariant;
            btn.Stroke = _primaryColor;
            btn.StrokeThickness = 2;
            icon.TextColor = _primaryColor;
            label.TextColor = _primaryColor;
        }
        else
        {
            btn.BackgroundColor = _background;
            btn.Stroke = Colors.Transparent;
            btn.StrokeThickness = 0;
            icon.TextColor = _textSecondary;
            label.TextColor = _textSecondary;
        }
    }

    private void UpdateConnectionStatus()
    {
        if (_isConnected)
        {
            if (ConnectionStatusText != null)
            {
                ConnectionStatusText.Text = "Conectado";
                ConnectionStatusText.TextColor = (Color)Application.Current.Resources["Secondary"];
            }
            if (ConnectionStatusDot != null)
                ConnectionStatusDot.BackgroundColor = (Color)Application.Current.Resources["Secondary"];
            var deviceLabel = this.FindByName<Label>("DeviceStatusText");
            if (deviceLabel != null)
            {
                deviceLabel.Text = "Conectado ao ESP32";
                deviceLabel.TextColor = (Color)Application.Current.Resources["Secondary"];
            }

            var connectBtnLabel = this.FindByName<Label>("ConnectButtonText");
            if (connectBtnLabel != null)
                connectBtnLabel.Text = "DESCONECTAR";

            if (Overlay != null)
                Overlay.IsVisible = false;
        }
        else
        {
            if (ConnectionStatusText != null)
            {
                ConnectionStatusText.Text = "Desconectado";
                ConnectionStatusText.TextColor = (Color)Application.Current.Resources["Danger"];
            }
            if (ConnectionStatusDot != null)
                ConnectionStatusDot.BackgroundColor = (Color)Application.Current.Resources["Danger"];
            var deviceLabel = this.FindByName<Label>("DeviceStatusText");
            if (deviceLabel != null)
            {
                deviceLabel.Text = "Desconectado";
                deviceLabel.TextColor = (Color)Application.Current.Resources["Danger"];
            }

            var connectBtnLabel = this.FindByName<Label>("ConnectButtonText");
            if (connectBtnLabel != null)
                connectBtnLabel.Text = "CONECTAR";

            if (Overlay != null)
                Overlay.IsVisible = true;
        }
    }

    // Event Handlers
    private void OnCompartmentTapped(object sender, TappedEventArgs e)
    {
        // The sender for the Tapped event is usually the TapGestureRecognizer.
        // Read CommandParameter from the recognizer, or fallback to the element's ClassId.
        string? param = null;

        if (sender is Microsoft.Maui.Controls.TapGestureRecognizer tap)
            param = tap.CommandParameter?.ToString();
        else if (sender is VisualElement ve)
            param = ve.ClassId;

        if (!string.IsNullOrWhiteSpace(param) && int.TryParse(param, out int compartment))
        {
            if (_selectedCompartments.Contains(compartment))
                _selectedCompartments.Remove(compartment);
            else
                _selectedCompartments.Add(compartment);

            UpdateCompartmentSelection();
        }
    }

    private async void OnHourBoxTapped(object sender, TappedEventArgs e)
    {
        _isSelectingHour = true;
        var currentHour = (TimePicker.Time ?? TimeSpan.Zero).Hours;
        var result = await DisplayPromptAsync("Selecionar Hora",
                                             "Digite a hora (0-23):",
                                             keyboard: Keyboard.Numeric,
                                             initialValue: currentHour.ToString(),
                                             maxLength: 2);

        if (!string.IsNullOrWhiteSpace(result) && int.TryParse(result, out int hour) && hour >= 0 && hour <= 23)
        {
            var minutes = (TimePicker.Time ?? TimeSpan.Zero).Minutes;
            var newTime = new TimeSpan(hour, minutes, 0);
            TimePicker.Time = newTime;
        }
        _isSelectingHour = false;
    }

    private async void OnMinuteBoxTapped(object sender, TappedEventArgs e)
    {
        _isSelectingMinute = true;
        var currentMinute = (TimePicker.Time ?? TimeSpan.Zero).Minutes;
        var result = await DisplayPromptAsync("Selecionar Minuto",
                                             "Digite o minuto (0-59):",
                                             keyboard: Keyboard.Numeric,
                                             initialValue: currentMinute.ToString("D2"),
                                             maxLength: 2);

        if (!string.IsNullOrWhiteSpace(result) && int.TryParse(result, out int minute) && minute >= 0 && minute <= 59)
        {
            var hours = (TimePicker.Time ?? TimeSpan.Zero).Hours;
            var newTime = new TimeSpan(hours, minute, 0);
            TimePicker.Time = newTime;
        }
        _isSelectingMinute = false;
    }

    private void OnConnectButtonTapped(object sender, TappedEventArgs e)
    {
        _isConnected = !_isConnected;
        UpdateConnectionStatus();
    }

    private async void OnSaveTapped(object sender, TappedEventArgs e)
    {
        // Validar seleção
        if (_selectedCompartments.Count == 0)
        {
            await DisplayAlert("Erro", "Selecione pelo menos um compartimento.", "OK");
            return;
        }

        if (!_isConnected)
        {
            var confirm = await DisplayAlert("Aviso",
                                            "Dispositivo não está conectado. Deseja salvar mesmo assim?",
                                            "Sim", "Não");
            if (!confirm) return;
        }

        // Criar ou atualizar alarme
        if (_editingAlarm != null)
        {
            // Atualizar existente (objeto já atualizado em memória)
            _editingAlarm.Time = TimePicker.Time ?? TimeSpan.Zero;
            _editingAlarm.Compartment = CompartmentEntry.Text;
            // active/inactive removed
            // No global service temos uma coleção observável; alterações no objeto serão refletidas.
        }
        else
        {
            // Criar novo
            var newAlarm = new Alarm
            {
                Time = TimePicker.Time ?? TimeSpan.Zero,
                Compartment = CompartmentEntry.Text,
                // active/inactive removed
            };

            AlarmService.AddAlarm(newAlarm);
        }

        // Feedback visual
        await DisplayAlert("Sucesso", "Alarme salvo com sucesso!", "OK");
        await Navigation.PopAsync();
    }

    private async void OnCancelTapped(object sender, TappedEventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnDeleteTapped(object sender, TappedEventArgs e)
    {
        if (_editingAlarm == null) return;

        var confirm = await DisplayAlert("Confirmar exclusão",
                                        "Tem certeza que deseja excluir este alarme?",
                                        "Sim", "Não");

        if (confirm)
        {
            AlarmService.RemoveAlarm(_editingAlarm);
            await Navigation.PopAsync();
        }
    }
}