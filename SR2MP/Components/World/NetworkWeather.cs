using SR2MP.Server.Managers;
using SR2MP.Shared.Utils;
using Starlight.Storage;

namespace SR2MP.Components.World;

[InjectIntoIL]
internal sealed class NetworkWeather : MonoBehaviour
{
    private float sinceLastSend;

    public void Update()
    {
        sinceLastSend += UnityEngine.Time.deltaTime;

        if (sinceLastSend < Timers.WeatherTimer) return;

        sinceLastSend = 0f;

        WeatherUpdateHelper.EnsureLookupInitialized();
        WeatherUpdateHelper.PublishWeather();
    }
}