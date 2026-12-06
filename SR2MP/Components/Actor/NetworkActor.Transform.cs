using SR2MP.Packets.Actor;
using SR2MP.Shared.Utils;

namespace SR2MP.Components.Actor;

internal sealed partial class NetworkActor
{
    public Vector3 previousPosition;
    public Vector3 nextPosition;
    private Vector3 lastSentPosition;
    
    public Quaternion previousRotation;
    public Quaternion nextRotation;
    private Quaternion lastSentRotation;
    
    private Vector3 lastSentVelocity;
    
    public float interpolationStart;
    public float interpolationEnd;

    private const int SettleSends = 2;
    private int settleSendsLeft;

    private const float PositionEpsilon = 0.02f;
    private const float RotationEpsilon = 1f;      // degrees
    private const float VelocityEpsilon = 0.05f;

    public void OnNetworkWorldUpdate(ActorUpdate update)
    {
        if (LocallyOwned || IsDestroyed)
            return;

        previousPosition   = transform.position;
        previousRotation   = transform.rotation;
        nextPosition       = update.Position;
        nextRotation       = update.Rotation;
        savedVelocity      = update.Velocity;
        interpolationStart = UnityEngine.Time.unscaledTime;
        interpolationEnd   = interpolationStart + Timers.ActorTimer;
    }
    
    private void UpdateInterpolation()
    {
        if (LocallyOwned || IsDestroyed || interpolationEnd <= interpolationStart)
            return;

        var now = UnityEngine.Time.unscaledTime;

        if (now <= interpolationEnd)
        {
            var t = Mathf.InverseLerp(interpolationStart, interpolationEnd, now);

            transform.position = Vector3.Lerp(previousPosition, nextPosition, t);
            transform.rotation = Quaternion.Lerp(previousRotation, nextRotation, t);
        }
        else
        {
            transform.position = nextPosition;
            transform.rotation = nextRotation;
        }

        if (rigidbody)
            rigidbody.velocity = savedVelocity;
    }

    private void SendWorldUpdate()
    {
        var currentPosition = transform.position;
        var currentRotation = transform.rotation;
        var currentVelocity = rigidbody ? rigidbody.velocity : Vector3.zero;

        var changed = (currentPosition - lastSentPosition).sqrMagnitude > PositionEpsilon * PositionEpsilon
                   || (currentVelocity - lastSentVelocity).sqrMagnitude > VelocityEpsilon * VelocityEpsilon
                   || Quaternion.Angle(currentRotation, lastSentRotation) > RotationEpsilon;

        if (changed)
            settleSendsLeft = SettleSends;
        else if (settleSendsLeft > 0)
            settleSendsLeft--;
        else
            return;

        lastSentPosition = currentPosition;
        lastSentRotation = currentRotation;
        lastSentVelocity = currentVelocity;

        previousPosition = currentPosition;
        previousRotation = currentRotation;
        nextPosition     = currentPosition;
        nextRotation     = currentRotation;

        var actorId = ActorId;

        if (actorId.Value == 0)
            return;

        SR2MP.Shared.Managers.ActorUpdateBatcher.Add(new ActorUpdate
        {
            ActorId  = actorId,
            Position = currentPosition,
            Rotation = currentRotation,
            Velocity = currentVelocity
        });
    }
}