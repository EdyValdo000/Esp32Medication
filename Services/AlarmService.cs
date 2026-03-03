using System.Collections.ObjectModel;
using Esp32Medication.Models;
using System;

namespace Esp32Medication.Services;

public static class AlarmService
{
    public static ObservableCollection<Alarm> Alarms { get; } = new ObservableCollection<Alarm>
    {
        new Alarm { Time = new TimeSpan(7,0,0), Compartment = "1", IsActive = true },
        new Alarm { Time = new TimeSpan(8,30,0), Compartment = "2", IsActive = true },
        new Alarm { Time = new TimeSpan(12,0,0), Compartment = "3", IsActive = false },
        new Alarm { Time = new TimeSpan(18,45,0), Compartment = "1", IsActive = false },
        new Alarm { Time = new TimeSpan(22,0,0), Compartment = "2", IsActive = true }
    };

    public static void AddAlarm(Alarm alarm)
    {
        if (alarm == null) return;
        Alarms.Add(alarm);
    }

    public static void RemoveAlarm(Alarm alarm)
    {
        if (alarm == null) return;
        Alarms.Remove(alarm);
    }
}
