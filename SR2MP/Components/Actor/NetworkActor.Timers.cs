namespace SR2MP.Components.Actor;

/// <summary>
/// Hen reproduction, chicks growing up and things that expire
/// </summary>
internal sealed partial class NetworkActor
{
    private Reproduce? reproduce;
    private TransformAfterTime? transformAfterTime;
    private DestroyAfterTime? destroyAfterTime;

    private bool vanillaReproduceEnabled;
    private bool vanillaTransformEnabled;
    private bool vanillaDestroyEnabled;

    private void InitializeTimers()
    {
        reproduce = GetComponent<Reproduce>();
        transformAfterTime = GetComponent<TransformAfterTime>();
        destroyAfterTime = GetComponent<DestroyAfterTime>();

        if (reproduce != null)
            vanillaReproduceEnabled = reproduce.enabled;

        if (transformAfterTime != null)
            vanillaTransformEnabled = transformAfterTime.enabled;

        if (destroyAfterTime != null)
            vanillaDestroyEnabled = destroyAfterTime.enabled;
    }

    private void ApplyTimerGate()
    {
        if (reproduce != null)
            reproduce.enabled = LocallyOwned && vanillaReproduceEnabled;

        if (transformAfterTime != null)
            transformAfterTime.enabled = LocallyOwned && vanillaTransformEnabled;

        if (destroyAfterTime != null)
            destroyAfterTime.enabled = LocallyOwned && vanillaDestroyEnabled;
    }

    private void ResetTimersToVanilla()
    {
        if (reproduce != null)
            reproduce.enabled = vanillaReproduceEnabled;

        if (transformAfterTime != null)
            transformAfterTime.enabled = vanillaTransformEnabled;

        if (destroyAfterTime != null)
            destroyAfterTime.enabled = vanillaDestroyEnabled;
    }
}