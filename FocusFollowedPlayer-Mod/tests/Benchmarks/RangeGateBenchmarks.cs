using BenchmarkDotNet.Attributes;

namespace FocusFollowedPlayer.Benchmarks;

/// <summary>
///     The range gate is asked by the glow and by the arrow: inside, outside and the hysteresis band are the three
///     paths.
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class RangeGateBenchmarks
{
    private float _band;
    private float _far;
    private RangeGate _gate = new();
    private float _near;
    private float _range;

    [GlobalSetup]
    public void Setup()
    {
        _range = 40f;
        _near = 12f;
        _far = 95f;
        _band = 41.5f; // between the range and range + margin: the gate keeps its last answer
        _gate = new RangeGate();
    }

    [Benchmark(Baseline = true)]
    public bool Inside()
    {
        return _gate.Evaluate(_near, _range);
    }

    [Benchmark]
    public bool Outside()
    {
        return _gate.Evaluate(_far, _range);
    }

    [Benchmark]
    public bool HysteresisBand()
    {
        return _gate.Evaluate(_band, _range);
    }
}
