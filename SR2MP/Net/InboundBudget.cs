using System.Collections.Concurrent;
using System.Net;

namespace SR2MP.Net;

/// <summary>
/// How much one connection may send to the host
/// </summary>
internal sealed class InboundBudget(double packetsPerSecond, double packetBurst, double bytesPerSecond, double byteBurst)
{
    private sealed class Bucket
    {
        internal double Packets;
        internal double Bytes;
        internal long Last;
        internal long Dropped;
        internal long LoggedAt;
    }

    private readonly ConcurrentDictionary<IPEndPoint, Bucket> buckets = new();

    /// <summary>
    /// Whether a packet of this size is within this connection's allowance
    /// </summary>
    internal bool Allow(IPEndPoint from, int bytes)
    {
        var now = Environment.TickCount64;
        var bucket = buckets.GetOrAdd(from, _ => new Bucket { Packets = packetBurst, Bytes = byteBurst, Last = now });

        lock (bucket)
        {
            var seconds = Math.Max(0, now - bucket.Last) / 1000.0;

            bucket.Last = now;
            bucket.Packets = Math.Min(packetBurst, bucket.Packets + (seconds * packetsPerSecond));
            bucket.Bytes = Math.Min(byteBurst, bucket.Bytes + (seconds * bytesPerSecond));

            if (bucket.Packets >= 1 && bucket.Bytes >= bytes)
            {
                bucket.Packets -= 1;
                bucket.Bytes -= bytes;

                return true;
            }

            bucket.Dropped++;

            if (now - bucket.LoggedAt > 10000)
            {
                bucket.LoggedAt = now;
                SrLogger.LogWarning($"{from} is sending more than the host takes from one connection: {bucket.Dropped} packets dropped so far.");
            }

            return false;
        }
    }

    /// <summary>
    /// Forgets a connection that has gone
    /// </summary>
    internal void Forget(IPEndPoint from) => buckets.TryRemove(from, out _);
}