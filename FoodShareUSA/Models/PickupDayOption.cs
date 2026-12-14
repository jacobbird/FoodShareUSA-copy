using System.ComponentModel;

namespace FoodShareUSA.Models;

public sealed class PickupDayOption(string name, bool isSelected) : INotifyPropertyChanged
{
    private bool isSelected = isSelected;

    public string Name { get; } = name;

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (isSelected == value)
            {
                return;
            }

            isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}