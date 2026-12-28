namespace Fractals.Core.Recipes;

/// <summary>Remembers what the visitor has changed, to take it back and to do it again.</summary>
/// <param name="now">The recipe at the beginning.</param>
/// <param name="time">The clock.</param>
public sealed class History(Recipe now, TimeProvider time)
{
    /// <summary>So many changes can be taken back.</summary>
    public const int Longest = 50;

    // Whoever drags a ring makes dozens of changes per second and still means a single one.
    private static readonly TimeSpan s_pause = TimeSpan.FromSeconds(1);

    // Everything before now, now, and what has been taken back.
    private readonly List<Recipe> _all = [now];
    private int _index;
    private string? _lastWhat;
    private long _lastTime;

    /// <summary>The recipe that is shown.</summary>
    public Recipe Now => _all[_index];

    /// <summary>True if there is something to take back.</summary>
    public bool CanUndo => _index > 0;

    /// <summary>True if something has been taken back.</summary>
    public bool CanRedo => _index < _all.Count - 1;

    /// <summary>Another recipe takes the place of the one that is shown. What has been taken back before is forgotten.</summary>
    /// <param name="next">The new one.</param>
    /// <param name="what">
    /// What the visitor has changed, for example "knife". Changes of the same thing within a second count as one. Null for everything that is
    /// done with a single click: it always counts for itself.
    /// </param>
    public void Change(Recipe next, string? what = null)
    {
        if (next == Now)
        {
            return;
        }

        bool goesOn = what is not null && what == _lastWhat && time.GetElapsedTime(_lastTime) < s_pause;
        (_lastWhat, _lastTime) = (what, time.GetTimestamp());
        _all.RemoveRange(_index + 1, _all.Count - _index - 1);
        if (goesOn)
        {
            _all[_index] = next;
            return;
        }

        _all.Add(next);
        if (_all.Count > Longest + 1)
        {
            _all.RemoveAt(0);
        }

        _index = _all.Count - 1;
    }

    /// <summary>Takes the last change back.</summary>
    public void Undo() => Go(-1);

    /// <summary>Does again what has been taken back last.</summary>
    public void Redo() => Go(1);

    private void Go(int steps)
    {
        _index = Math.Clamp(_index + steps, 0, _all.Count - 1);
        _lastWhat = null; // whatever comes next is a change of its own
    }
}
