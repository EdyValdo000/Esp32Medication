using System;
using Esp32Medication.Models;
using Esp32Medication.Services;

namespace Esp32Medication.Pages;

public partial class AlarmePage : ContentPage
{
    public AlarmePage()
    {
        InitializeComponent();

        AlarmsCollection.ItemsSource = AlarmService.Alarms;
    }

    private async void OnAddAlarmClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new NewAlarmPage());
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        Alarm? alarm = null;

        // common cases: Button or ImageButton
        if (sender is Button btn && btn.CommandParameter is Alarm a1)
            alarm = a1;
        else if (sender is ImageButton ib && ib.CommandParameter is Alarm a2)
            alarm = a2;
        else if (sender is BindableObject bo)
        {
            // try to read CommandParameter via known BindableProperties
            try
            {
                var val = bo.GetValue(ImageButton.CommandParameterProperty);
                if (val is Alarm a3) alarm = a3;
                else
                {
                    val = bo.GetValue(Button.CommandParameterProperty);
                    if (val is Alarm a4) alarm = a4;
                }
            }
            catch { /* ignore */ }
        }

        if (alarm != null)
        {
            await Navigation.PushAsync(new NewAlarmPage(alarm));
        }
    }
}
