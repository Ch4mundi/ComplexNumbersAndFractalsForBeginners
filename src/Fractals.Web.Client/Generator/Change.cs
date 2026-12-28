using Fractals.Core.Recipes;

namespace Fractals.Web.Client.Generator;

/// <summary>What a control of the workbench makes of the recipe.</summary>
/// <param name="Next">The new recipe.</param>
/// <param name="What">See <see cref="History.Change"/>: a name for everything that is dragged, null for a single click.</param>
public readonly record struct Change(Recipe Next, string? What = null);
