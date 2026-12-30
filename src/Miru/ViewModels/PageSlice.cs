using CommunityToolkit.Mvvm.ComponentModel;

namespace Vaporsoft.Miru.ViewModels;

/// <summary>A finite visible portion of a list, with its anchor retained through resize and live readings.</summary>
/// <typeparam name="T">An item to show.</typeparam>
public sealed class PageSlice<T> : ObservableObject
{
    /// <summary>The stable item key.</summary>
    private readonly Func<T, string> _key;
    /// <summary>The complete ordered input.</summary>
    private T[] _source = [];
    /// <summary>Page capacity, page count, selected page and retained anchor position.</summary>
    private int _capacity = 1, _count, _selected = -1, _anchor;
    /// <summary>Prevents binding feedback from reentering an update.</summary>
    private bool _updating;

    /// <summary>Creates a slice, using an identity that does not change with a reading's values.</summary>
    /// <param name="key">The item's identity.</param>
    public PageSlice(Func<T, string> key) => _key = key;

    /// <summary>Only the items on the current page are realized by the view.</summary>
    public LiveList<T> Items { get; } = [];

    /// <summary>The number of available pages.</summary>
    public int PageCount => _count;

    /// <summary>Whether the list needs a page selector.</summary>
    public bool HasPages => _count > 1;

    /// <summary>The selected page, starting at zero, or -1 for an empty list.</summary>
    public int SelectedIndex
    {
        get => _selected;
        set
        {
            if (!_updating && value >= 0 && value < _count && value != _selected)
            {
                _anchor = value * _capacity;
                Update();
            }
        }
    }

    /// <summary>Raised before a new visible subset replaces the current one.</summary>
    public event Action<IReadOnlyList<T>, int>? Changing;

    /// <summary>Fits a different number of items into the available content area.</summary>
    /// <param name="capacity">The number of whole items that fit.</param>
    public void Fit(int capacity)
    {
        capacity = Math.Max(1, capacity);
        if (_capacity != capacity)
        {
            _capacity = capacity;
            Update();
        }
    }

    /// <summary>Updates the source without confusing revised readings with new items.</summary>
    /// <param name="source">The complete ordered reading.</param>
    public void Show(IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var old = _source;
        var index = _anchor;
        _source = source.ToArray();
        if (index < old.Length)
        {
            var identity = _key(old[index]);
            var ordinal = old.Take(index).Count(item => _key(item) == identity);
            var found = Enumerable.Range(0, _source.Length).Where(i => _key(_source[i]) == identity).Skip(ordinal).DefaultIfEmpty(-1).First();
            if (found >= 0)
            {
                _anchor = found;
            }
        }

        Update();
    }

    /// <summary>Updates the viewport subset and synchronizes the selector.</summary>
    private void Update()
    {
        _anchor = Math.Clamp(_anchor, 0, Math.Max(0, _source.Length - 1));
        var total = (_source.Length + _capacity - 1) / _capacity;
        var next = total == 0 ? -1 : _anchor / _capacity;
        var rows = _source.Skip(Math.Max(0, next) * _capacity).Take(_capacity).ToArray();
        var old = _selected;
        var count = _count;
        _updating = true;
        try
        {
            if (count != total || !rows.SequenceEqual(Items))
            {
                Changing?.Invoke(rows, total);
            }

            _count = total;
            _selected = next;
            Items.Show(rows);
            if (count != total)
            {
                OnPropertyChanged(nameof(PageCount));
                OnPropertyChanged(nameof(HasPages));
            }

            if (old != next || count != total)
            {
                OnPropertyChanged(nameof(SelectedIndex));
            }
        }
        finally
        {
            _updating = false;
        }
    }
}
