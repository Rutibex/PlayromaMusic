using PlayromaMusic.Core.GenerationLab;
using PlayromaMusic.Generators.Algorithms;
using PlayromaMusic.Generators.Graphs;

namespace PlayromaMusic.Tests;

public sealed class GraphEvaluationTests
{
    [Fact]
    public void GraphBranchesIntoIndependentMapperOutputs()
    {
        AlgorithmSeries source = new(
            new[] { -1.0, 0.0, 1.0, 2.0, 3.0 },
            new[] { 0.9, 0.1, 0.7, 0.2, 0.5 });
        ValueGraphDefinition graph = GraphPresetFactory.CreateDefault();
        GraphEvaluationResult result = new ValueGraphEvaluator().Evaluate(source, graph);

        Assert.Equal(source.Count, result.PitchValues.Length);
        Assert.Equal(source.Count, result.RhythmValues.Length);
        Assert.Equal(source.Count, result.VelocityValues.Length);
        Assert.Equal(source.Count, result.ControlValues.Length);
        Assert.NotEqual(result.PitchValues, result.RhythmValues);
        Assert.Contains("pitch-shaper", result.NodeValues.Keys);
    }

    [Fact]
    public void EveryTransformKindProducesFiniteValues()
    {
        double[] sourceValues = { -2, -1, 0, 0.25, 0.75, 1, 2, 4 };
        foreach (ValueTransformKind kind in Enum.GetValues<ValueTransformKind>())
        {
            ValueGraphDefinition graph = new()
            {
                Nodes = new List<ValueTransformNodeDefinition>
                {
                    new()
                    {
                        Id = "test",
                        Name = "Test",
                        Kind = kind,
                        InputNodeId = "source.primary",
                        Parameters = new Dictionary<string, double>
                        {
                            ["Alpha"] = 0.3,
                            ["Exponent"] = 1.5,
                            ["Levels"] = 5,
                            ["Threshold"] = 0.4,
                            ["Scale"] = 2,
                            ["Offset"] = 0.1,
                            ["Samples"] = 2,
                            ["Bias"] = 0.1,
                            ["Minimum"] = 0,
                            ["Maximum"] = 1
                        }
                    }
                },
                PitchOutputNodeId = "test",
                RhythmOutputNodeId = "test",
                VelocityOutputNodeId = "test",
                ControlOutputNodeId = "test"
            };
            GraphEvaluationResult result = new ValueGraphEvaluator().Evaluate(
                new AlgorithmSeries(sourceValues, sourceValues.Reverse().ToArray()),
                graph);
            Assert.All(result.PitchValues, value => Assert.True(double.IsFinite(value), kind.ToString()));
        }
    }
}
