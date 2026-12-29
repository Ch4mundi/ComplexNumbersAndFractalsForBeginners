using Fractals.Core;

namespace Fractals.Web.Client.Interop;

/// <summary>
/// A picture that the visitor can move and zoom. This knows where the visitor is and how far they may go. What draws the picture is
/// <see cref="FractalView"/> with the graphics card, and <see cref="DrawnView"/> without it. JavaScript reports what the hands do (js/gestures.js).
/// </summary>
/// <param name="changed">Called after the view has changed.</param>
/// <param name="noted">Called when the visitor needs an explanation.</param>
public abstract class MovableView(Action changed, Action<FractalNote> noted)
{
    private bool _isAtHome = true;

    /// <summary>What can be seen now. Null as long as the element has no size.</summary>
    public View? View { get; private set; }

    /// <summary>The size of the picture in pixels of the screen.</summary>
    public PictureSize Size { get; private set; }

    /// <summary>The part of the plane that can be seen now, for whatever lies on the picture.</summary>
    public Area Area
    {
        get
        {
            if (View is null)
            {
                return default;
            }

            (double x, double y, double halfHeight) = (View.X.High, View.Y.High, View.Width / 2 * Size.Height / Size.Width);
            return new Area(x - View.Width / 2, y - halfHeight, x + View.Width / 2, y + halfHeight);
        }
    }

    /// <summary>How many times larger everything appears than at the beginning.</summary>
    public double Zoom => View is null ? 1 : Home.Width / View.Width;

    /// <summary>What can be seen at the beginning.</summary>
    public View Home => View.Around(HomeArea, Size);

    /// <summary>
    /// True until the visitor or the program goes somewhere else, and again when they are back. Then the whole fractal can be seen, whatever the size.
    /// </summary>
    public bool IsAtHome => _isAtHome || View is { } view && view.IsLike(Home, Size);

    /// <summary>What can be seen now in a picture of which size. Null at the beginning.</summary>
    public (View View, PictureSize Size)? Shown => IsAtHome || View is null ? null : (View, Size);

    /// <summary>The part of the plane that can be seen at the beginning in every window.</summary>
    protected abstract Area HomeArea { get; }

    /// <summary>The smallest width to which the visitor can zoom.</summary>
    protected abstract double Deepest { get; }

    /// <summary>The smallest width to which the program can go.</summary>
    protected virtual double DeepestForProgram => Deepest;

    /// <summary>Goes back to the beginning.</summary>
    public void GoHome()
    {
        Stay();
        _isAtHome = true;
        if (Size.Width > 0)
        {
            View = Home;
            Send();
            changed();
        }
    }

    /// <summary>Zooms around the middle, in a short movement.</summary>
    /// <param name="factor">2 shows everything twice as large.</param>
    public abstract void ZoomBy(double factor);

    /// <summary>Goes to a certain place.</summary>
    /// <param name="view">What is to be seen.</param>
    protected void Go(View view)
    {
        _isAtHome = false;
        View = view with { Width = Math.Max(view.Width, DeepestForProgram) };
        Send();
        changed();
    }

    /// <summary>Has the present view drawn.</summary>
    protected abstract void Send();

    /// <summary>Ends a zoom that is still on its way.</summary>
    protected abstract void Stay();

    /// <summary>The allowed view that is closest to this one, so that nobody gets lost.</summary>
    protected virtual View Hold(View view) => view.Near(Home);

    /// <summary>The visitor zooms, and this place stays where it is.</summary>
    protected virtual void ZoomingAround((TwoDoubles X, TwoDoubles Y) place)
    {
    }

    /// <summary>JavaScript: the picture has another size, or it has one for the first time.</summary>
    protected virtual void Resized(int width, int height)
    {
        Size = new PictureSize(width, height);
        View = _isAtHome || View is null ? Home : View with { Width = Math.Max(View.Width, Deepest) };
        Send();
        changed();
    }

    /// <summary>JavaScript: the visitor has dragged the picture so many pixels to the right and down.</summary>
    protected void Moved(double right, double down)
    {
        if (View is not null)
        {
            Follow(View.MoveBy(right, down, Size));
        }
    }

    /// <summary>JavaScript: the visitor has zoomed, and this pixel should stay where it is.</summary>
    protected void Zoomed(double factor, double right, double down)
    {
        if (View is null)
        {
            return;
        }

        ZoomingAround(View.At(right, down, Size));

        // The widest view is four times as wide as the beginning. Going there step by step must not move the picture to the side.
        factor = Math.Max(factor, View.Width / (4 * Home.Width));
        View closer = View.ZoomAround(factor, right, down, Size, Deepest);
        if (factor > 1 && View.Width < Deepest * 1.0001) // not compared with the closer view: a gentle zoom begins with steps that hardly change anything
        {
            noted(FractalNote.Deepest);
        }

        Follow(closer);
    }

    /// <summary>JavaScript: the visitor has pressed the key 0, or needs an explanation.</summary>
    protected virtual void Noted(string what)
    {
        switch (what)
        {
            case "home":
                GoHome();
                break;
            case "wheel":
                noted(FractalNote.Wheel);
                break;
            case "finger":
                noted(FractalNote.Finger);
                break;
        }
    }

    private void Follow(View view)
    {
        _isAtHome = false;
        View = Hold(view);
        Send();
        changed();
    }
}
