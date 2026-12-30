using System.Collections.ObjectModel;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>A list that changes only where its content does, so that the screen keeps its place and draws little.</summary>
/// <typeparam name="T">What is in the list.</typeparam>
public sealed class LiveList<T> : ObservableCollection<T>
{
    /// <summary>Makes the list equal to other items.</summary>
    /// <param name="items">The items.</param>
    public void Show(IEnumerable<T> items)
    {
        var count = 0;
        foreach (var item in items ?? [])
        {
            if (count == Count)
            {
                Add(item);
            }
            else if (!EqualityComparer<T>.Default.Equals(this[count], item))
            {
                this[count] = item;
            }

            count++;
        }

        while (Count > count)
        {
            RemoveAt(Count - 1);
        }
    }
}
