using System.Diagnostics;
using System.Numerics;
using Fractals.Core;

namespace Fractals.Web.Client.Demos;

/// <summary>Measures how fast this device calculates.</summary>
public static class StepBenchmark
{
    private const int StepsAtOnce = 20_000;
    private const int WarmUpRounds = 10;
    private const int Rounds = 15;

    private static readonly TimeSpan RoundLength = TimeSpan.FromMilliseconds(40);

    // The middle of the second largest circle of the Mandelbrot set. Its orbit never flees, and Escape has no shortcut for it.
    private static readonly Complex Inside = new(-0.1226, 0.7449);

    /// <summary>
    /// Measures for about a second how many steps z² + c this device makes per second. Between the rounds, the page can react.
    /// </summary>
    /// <exception cref="OperationCanceledException">It has been stopped.</exception>
    public static async Task<double> MeasureAsync(CancellationToken stop)
    {
        // At first .NET interprets the code step by step. What runs often is translated into WebAssembly while the app is
        // running, and then becomes many times faster. Pictures take long enough for the fast version to count.
        for (int round = 0; round < WarmUpRounds; round++)
        {
            MeasureRound();
            await Task.Delay(1, stop);
        }

        var results = new double[Rounds];
        for (int round = 0; round < results.Length; round++)
        {
            results[round] = MeasureRound();
            await Task.Delay(1, stop);
        }

        // The middle value, because the device may have been busy with something else in some rounds.
        Array.Sort(results);
        return results[results.Length / 2];
    }

    private static double MeasureRound()
    {
        long steps = 0;
        long start = Stopwatch.GetTimestamp();
        TimeSpan elapsed;
        do
        {
            steps += Escape.Count(Family.Mandelbrot, Complex.Zero, Inside, StepsAtOnce);
            elapsed = Stopwatch.GetElapsedTime(start);
        }
        while (elapsed < RoundLength);

        return steps / elapsed.TotalSeconds;
    }
}
