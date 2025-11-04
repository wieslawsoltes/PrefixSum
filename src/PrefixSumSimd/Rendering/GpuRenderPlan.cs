namespace PrefixSumSimd.Rendering;

/// <summary>
/// Placeholder for future GPU rendering integration.
/// </summary>
public sealed class GpuRenderPlan
{
    /// <summary>
    /// Identifier for future shader binding generation.
    /// </summary>
    public string PipelineHint { get; }

    public GpuRenderPlan(string pipelineHint)
    {
        PipelineHint = pipelineHint;
    }
}
