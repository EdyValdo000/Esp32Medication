using System;
using Esp32Medication.Models;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Esp32Medication.Pages;

public partial class ConnectionPopup : ContentPage
{
    bool _option1Selected = false;
    bool _option2Selected = true; // matches the HTML design where second is selected
    Alarm? _editingAlarm;

    public ConnectionPopup()
    {
        InitializeComponent();
        UpdateOptionsUI();
    }

    public ConnectionPopup(Alarm? alarm = null) : this()
    {
        _editingAlarm = alarm;

        if (alarm != null)
        {
            // show alarm time
            TimeSpan at = alarm.Time;
            TimeLabel.Text = $"{at.Hours:D2}:{at.Minutes:D2}";
            PopupTimePicker.Time = at;
        }

        // listen to timepicker changes
        PopupTimePicker.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(PopupTimePicker.Time))
            {
                var t = PopupTimePicker.Time ?? TimeSpan.Zero;
                TimeLabel.Text = $"{t.Hours:D2}:{t.Minutes:D2}";
            }
        };
    }

    void UpdateOptionsUI()
    {
        // Resolve colors from application resources
        var primary = (Color)Application.Current.Resources["Primary"];
        var primaryLight = (Color)Application.Current.Resources["PrimaryLight"];
        var border = (Color)Application.Current.Resources["Border"];
        var surface = (Color)Application.Current.Resources["Surface"];
        var surfaceVariant = (Color)Application.Current.Resources["SurfaceVariant"];

        // Option 1 visuals (Checkbox as Border)
        Checkbox1.BackgroundColor = _option1Selected ? primary : surface;
        Checkbox1.Stroke = _option1Selected ? primary : border;
        Checkbox1.StrokeThickness = _option1Selected ? 1 : 1;
        CheckMark1.IsVisible = _option1Selected;

        // Option container background
        Option1.BackgroundColor = _option1Selected ? surfaceVariant : Colors.Transparent;

        // Option 2 visuals
        Checkbox2.BackgroundColor = _option2Selected ? primary : (_option2Selected ? surfaceVariant : surface);
        Checkbox2.Stroke = _option2Selected ? primary : border;
        Checkbox2.StrokeThickness = _option2Selected ? 1 : 1;
        CheckMark2.IsVisible = _option2Selected;
        Option2.BackgroundColor = _option2Selected ? surfaceVariant : Colors.Transparent;
    }

    void OnOption1Tapped(object? sender, EventArgs e)
    {
        _option1Selected = !_option1Selected;
        if (_option1Selected) _option2Selected = false; // mutually exclusive like the HTML example
        UpdateOptionsUI();
    }

    void OnOption2Tapped(object? sender, EventArgs e)
    {
        _option2Selected = !_option2Selected;
        if (_option2Selected) _option1Selected = false;
        UpdateOptionsUI();
    }

    void OnTimeLabelTapped(object? sender, EventArgs e)
    {
        // toggle time picker visibility and focus it
        if (PopupTimePicker == null) return;
        PopupTimePicker.IsVisible = !PopupTimePicker.IsVisible;
        if (PopupTimePicker.IsVisible)
            PopupTimePicker.Focus();
    }

    void OnConfirmClicked(object? sender, EventArgs e)
    {
        // if editing an alarm, update its time
        if (_editingAlarm != null)
        {
            TimeSpan newTime;
            if (PopupTimePicker.IsVisible)
                newTime = PopupTimePicker.Time ?? TimeSpan.Zero;
            else
            {
                var parts = TimeLabel.Text?.Split(':');
                if (parts != null && parts.Length >= 2 && int.TryParse(parts[0], out var hh) && int.TryParse(parts[1], out var mm))
                    newTime = new TimeSpan(hh, mm, 0);
                else
                    newTime = TimeSpan.Zero;
            }

            _editingAlarm.Time = newTime;
        }
        // Close the popup or navigate back. For now just dismiss the page if it's modal.
        if (Navigation.ModalStack.Count > 0)
        {
            Navigation.PopModalAsync();
            return;
        }

        // Otherwise, navigate back if possible
        if (Navigation.NavigationStack.Count > 1)
            Navigation.PopAsync();
    }
}
