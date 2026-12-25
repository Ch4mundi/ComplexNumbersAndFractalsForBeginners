using System.Numerics;

namespace Fractals.Core.Tests;

public class BranchesTests
{
    private static readonly Complex I = Complex.ImaginaryOne;

    // Up, then to the left (times i) and to the right (times -i), each half as long.
    [Test]
    public void At_every_tip_stand_smaller_copies()
    {
        List<Arrow> arrows = Branches.Grow(8 * I, [0.5 * I, -0.5 * I], 2);

        Assert.That(arrows, Is.EqualTo(new[]
        {
            new Arrow(0, 8 * I, 0, -1),
            new Arrow(8 * I, -4, 1, 0),
            new Arrow(8 * I, 4, 1, 1),
            new Arrow(-4 + 8 * I, -2 * I, 2, 0),
            new Arrow(-4 + 8 * I, 2 * I, 2, 1),
            new Arrow(4 + 8 * I, 2 * I, 2, 0),
            new Arrow(4 + 8 * I, -2 * I, 2, 1),
        }));
    }

    // What grows on the first branch is the whole plant once more, turned and shrunk by the factor and moved to its place.
    [Test]
    public void Every_branch_is_a_copy_of_the_whole_plant()
    {
        Complex first = new(1, 5), factor = new(0.7, 0.2);
        Complex[] factors = [factor, new(0.1, -0.5)];
        List<Arrow> whole = Branches.Grow(first, factors, 0.01);

        List<Arrow> smaller = Branches.Grow(first, factors, 0.01 / factor.Magnitude * 1.0001);

        Assert.That(smaller, Has.Count.GreaterThan(500));
        Assert.That(whole, Has.Count.GreaterThan(smaller.Count));
        foreach (Arrow arrow in smaller)
        {
            Complex tip = first + factor * arrow.Tip;
            Assert.That(whole.Min(other => (other.Tip - tip).Magnitude), Is.LessThan(1e-12));
        }
    }

    [Test]
    public void A_factor_that_does_not_shrink_is_rejected([Values(1.0, -1.2, double.NaN)] double factor)
    {
        Assert.That(() => Branches.Grow(1, [0.5, factor], 0.1), Throws.ArgumentException);
        Assert.That(() => Branches.Grow(1, [0.5], 0), Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
