using BenchmarkDotNet.Attributes;

namespace FocusFollowedPlayer.Benchmarks;

/// <summary>
///     The hex text of a colour setting: written for the colour boxes of the F1 menu on every draw, read when a player
///     types a colour.
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class ColorHexBenchmarks
{
    private string _bad;
    private int _blue;
    private int _green;
    private int _red;
    private string _text;

    [GlobalSetup]
    public void Setup()
    {
        _red = 12;
        _green = 200;
        _blue = 300; // over the limit: clamped
        _text = " #0cC8fF ";
        _bad = "#12345Z";
    }

    [Benchmark(Baseline = true)]
    public string Format()
    {
        return ColorHex.Format(_red, _green, _blue);
    }

    [Benchmark]
    public int Parse()
    {
        int r;
        int g;
        int b;
        return ColorHex.TryParse(_text, out r, out g, out b) ? r + g + b : -1;
    }

    [Benchmark]
    public bool ParseWrongText()
    {
        int r;
        int g;
        int b;
        return ColorHex.TryParse(_bad, out r, out g, out b);
    }
}
