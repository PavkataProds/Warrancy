using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace WarrancyApplication;

/// <summary>
/// ObservableCollection that supports batch replacement via a single Reset notification,
/// preventing per-item insertion animations that cause visible "blinking" in CollectionViews.
/// </summary>
public class RangeObservableCollection<T> : ObservableCollection<T>
{
    /// <summary>
    /// Replaces all items in the collection and fires a single Reset notification
    /// instead of individual Add/Remove notifications.
    /// </summary>
    public void ReplaceAll(IList<T> newItems)
    {
        Items.Clear();
        foreach (var item in newItems)
            Items.Add(item);
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs("Count"));
        OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs("Item[]"));
    }
}
