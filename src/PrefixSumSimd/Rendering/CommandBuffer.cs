using System.Runtime.InteropServices;

namespace PrefixSumSimd.Rendering;

public sealed class CommandBuffer
{
    private readonly List<RenderCommand> _commands = new();

    public int Count => _commands.Count;

    public ReadOnlySpan<RenderCommand> GetSpan() => CollectionsMarshal.AsSpan(_commands);

    public void Clear() => _commands.Clear();

    public void Add(RenderCommand command) => _commands.Add(command);
}
