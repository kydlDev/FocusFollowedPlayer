using BenchmarkDotNet.Attributes;

namespace FocusFollowedPlayer.Benchmarks
{
    /// <summary>The range gate is asked once per tracked creature per frame: inside, outside and the hysteresis band are the three paths.</summary>
    [MemoryDiagnoser]
    public class RangeGateBenchmarks
    {
        RangeGate _gate;
        float _range, _near, _far, _band;

        [GlobalSetup]
        public void Setup()
        {
            _range = 40f;
            _near = 12f;
            _far = 95f;
            _band = 41.5f;   // between the range and range + margin: the gate keeps its last answer
            _gate = new RangeGate();
        }

        [Benchmark(Baseline = true)]
        public bool Inside() => _gate.Evaluate(_near, _range);

        [Benchmark]
        public bool Outside() => _gate.Evaluate(_far, _range);

        [Benchmark]
        public bool HysteresisBand() => _gate.Evaluate(_band, _range);
    }
}
