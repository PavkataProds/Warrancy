using System.Collections.ObjectModel;
using WarrancyApplication.Models;

namespace WarrancyApplication;

public static class WarrantyRepository
{
    public static ObservableCollection<Warranty> Warranties { get; set; } = new();
}
