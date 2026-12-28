using Fractals.Core.Recipes;

namespace Fractals.Core.Tests;

public class HistoryTests
{
    private sealed class Clock : TimeProvider
    {
        public double Seconds { get; set; }

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp() => (long)(Seconds * 1000);
    }

    private readonly Clock _clock = new();

    private static Recipe Power(int power) => new(new BodyMotif(new Mandelbulb(power)));

    private static int PowerOf(History history) => ((BodyMotif)history.Now.Motif).Body.Power;

    [Test]
    public void Back_and_forth()
    {
        History history = new(Power(2), _clock);
        Assert.That((history.CanUndo, history.CanRedo), Is.EqualTo((false, false)));

        history.Change(Power(3));
        history.Change(Power(4));
        Assert.That((PowerOf(history), history.CanUndo, history.CanRedo), Is.EqualTo((4, true, false)));

        history.Undo();
        Assert.That((PowerOf(history), history.CanUndo, history.CanRedo), Is.EqualTo((3, true, true)));
        history.Undo();
        Assert.That((PowerOf(history), history.CanUndo, history.CanRedo), Is.EqualTo((2, false, true)));
        history.Redo();
        history.Redo();
        Assert.That(PowerOf(history), Is.EqualTo(4));
    }

    [Test]
    public void At_both_ends_nothing_happens()
    {
        History history = new(Power(2), _clock);
        history.Undo();
        history.Redo();
        Assert.That(PowerOf(history), Is.EqualTo(2));
    }

    [Test]
    public void A_new_change_forgets_what_has_been_taken_back()
    {
        History history = new(Power(2), _clock);
        history.Change(Power(3));
        history.Change(Power(4));
        history.Undo();
        history.Undo();
        history.Change(Power(5));

        Assert.That((PowerOf(history), history.CanRedo), Is.EqualTo((5, false)));
        history.Undo();
        Assert.That((PowerOf(history), history.CanUndo), Is.EqualTo((2, false)));
    }

    [Test]
    public void A_movement_counts_once_however_long_it_takes()
    {
        History history = new(Power(2), _clock);
        for (int power = 3; power <= 10; power++)
        {
            _clock.Seconds += 0.9;
            history.Change(Power(power), "power");
        }

        history.Undo();
        Assert.That((PowerOf(history), history.CanUndo), Is.EqualTo((2, false)));
        history.Redo();
        Assert.That(PowerOf(history), Is.EqualTo(10));
    }

    [Test]
    public void After_a_pause_or_with_something_else_a_new_change_begins()
    {
        History history = new(Power(2), _clock);
        history.Change(Power(3), "power");
        _clock.Seconds += 1.1;
        history.Change(Power(4), "power");
        history.Change(Power(4) with { Shape = Shape.All[1] }, "shape");
        history.Change(Power(5) with { Shape = Shape.All[1] }, "power");

        int count = 0;
        for (; history.CanUndo; count++)
        {
            history.Undo();
        }

        Assert.That(count, Is.EqualTo(4));
    }

    [Test]
    public void Clicks_always_count_for_themselves()
    {
        History history = new(Power(2), _clock);
        history.Change(Power(3));
        history.Change(Power(4));
        history.Undo();
        Assert.That(PowerOf(history), Is.EqualTo(3));
    }

    // Whoever takes something back and goes on with the same slider must not lose the place in between.
    [Test]
    public void After_undo_the_same_slider_begins_a_new_change()
    {
        History history = new(Power(2), _clock);
        history.Change(Power(3), "power");
        _clock.Seconds += 2;
        history.Change(Power(4), "power");
        history.Undo();
        history.Change(Power(5), "power");
        history.Undo();
        Assert.That(PowerOf(history), Is.EqualTo(3));
    }

    [Test]
    public void The_same_recipe_again_is_no_change()
    {
        History history = new(Power(2), _clock);
        history.Change(Power(3));
        history.Undo();
        history.Change(Power(2));
        Assert.That((history.CanUndo, history.CanRedo), Is.EqualTo((false, true)));
    }

    [Test]
    public void Fifty_changes_can_be_taken_back()
    {
        History history = new(Power(2), _clock);
        for (int i = 0; i < 70; i++)
        {
            history.Change(new Recipe(new BodyMotif(new Mandelbulb(8), 8, i / 100.0)));
        }

        int count = 0;
        for (; history.CanUndo; count++)
        {
            history.Undo();
        }

        Assert.That(count, Is.EqualTo(50));
        Assert.That(((BodyMotif)history.Now.Motif).Knife, Is.EqualTo(0.19), "the 51st from the end");
    }
}
