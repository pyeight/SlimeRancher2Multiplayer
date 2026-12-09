using JetBrains.Annotations;
using MelonLoader;
using SR2MP.Packets.World;
using SR2MP.Shared.Utils;
using Starlight.Storage;

namespace SR2MP.Components.Time;

[InjectIntoIL]
internal sealed class NetworkTime : MonoBehaviour
{
    private TimeDirector timeDirector;
    private float sendTimer;
    private double lastTime;

    private static int epoch;

    [UsedImplicitly]
    public void Awake() => timeDirector = GetComponent<TimeDirector>();

    public void Update()
    {
        sendTimer += UnityEngine.Time.deltaTime;

        var now = timeDirector._worldModel.worldTime;

        if (now < lastTime - 1d)
        {
            epoch++;
            sendTimer = Timers.TimeSyncTimer;
        }

        lastTime = now;

        if (sendTimer < Timers.TimeSyncTimer)
            return;

        sendTimer = 0;

        var packet = new WorldTimePacket
        {
            Time = now,
            Epoch = epoch
        };

        Main.Server.SendToAll(packet);
    }
}