using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Esp32Medication.Models;

public class Alarm : INotifyPropertyChanged
{
    public Alarm()
    {
        Id = Guid.NewGuid();
    }

    public Guid Id { get; set; }

    TimeSpan _time;
    public TimeSpan Time
    {
        get => _time;
        set { _time = value; OnPropertyChanged(); }
    }

    string _compartment = string.Empty;
    public string Compartment
    {
        get => _compartment;
        set { _compartment = value; OnPropertyChanged(); }
    }

    bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        set { _isActive = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
