using System.Collections;
using Il2CppMonomiPark.SlimeRancher.SceneManagement;

namespace SR2MP;

/// <summary>
/// Waits while the scene loader is loading, or with <c>false</c> until it starts
/// </summary>
internal sealed class WaitForSceneGroupLoad : IEnumerator
{
    private readonly bool waitsWhile;

    private SceneLoader loader = SystemContext.Instance.SceneLoader;

    public WaitForSceneGroupLoad(bool waitWhileLoading = true) => waitsWhile = waitWhileLoading;

    public object Current => loader;

    public bool MoveNext() => loader.IsSceneLoadInProgress == waitsWhile;

    public void Reset() => loader = SystemContext.Instance.SceneLoader;
}

/// <summary>
/// For a coroutine, waits a number of frames
/// </summary>
internal sealed class WaitFrames : IEnumerator
{
    private readonly int total;

    private int remaining;

    public WaitFrames(byte frames) => total = remaining = frames;

    public object? Current => null;

    public bool MoveNext() => remaining-- > 0;

    public void Reset() => remaining = total;
}