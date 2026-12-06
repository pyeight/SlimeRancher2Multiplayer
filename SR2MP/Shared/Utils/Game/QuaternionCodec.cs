namespace SR2MP.Shared.Utils;
// TODO: wrong namespace

internal static class QuaternionCodec
{
    private const float Range = 0.70710678f;
    private const int Bits = 10;
    private const int Mask = (1 << Bits) - 1;
    private const int Levels = Mask - 1;

    internal static uint Pack(Quaternion rotation)
    {
        var x = rotation.x;
        var y = rotation.y;
        var z = rotation.z;
        var w = rotation.w;

        var length = Mathf.Sqrt((x * x) + (y * y) + (z * z) + (w * w));

        if (length < 1e-6f)
        {
            x = y = z = 0f;
            w = 1f;
        }
        else
        {
            x /= length;
            y /= length;
            z /= length;
            w /= length;
        }

        var largest = 0;
        var largestValue = Mathf.Abs(x);

        if (Mathf.Abs(y) > largestValue) { largest = 1; largestValue = Mathf.Abs(y); }
        if (Mathf.Abs(z) > largestValue) { largest = 2; largestValue = Mathf.Abs(z); }
        if (Mathf.Abs(w) > largestValue) { largest = 3; }

        var components = new[] { x, y, z, w };

        if (components[largest] < 0f)
        {
            for (var i = 0; i < 4; i++)
                components[i] = -components[i];
        }

        uint packed = (uint)largest << 30;
        var shift = 20;

        for (var i = 0; i < 4; i++)
        {
            if (i == largest) continue;

            var scaled = Mathf.Clamp(components[i] / Range, -1f, 1f) * 0.5f + 0.5f;

            packed |= (uint)Mathf.RoundToInt(scaled * Levels) << shift;
            shift -= Bits;
        }

        return packed;
    }

    internal static Quaternion Unpack(uint packed)
    {
        var largest = (int)(packed >> 30);
        var components = new float[4];
        var shift = 20;
        var sum = 0f;

        for (var i = 0; i < 4; i++)
        {
            if (i == largest) continue;

            var raw = (packed >> shift) & Mask;
            var value = (((raw / (float)Levels) - 0.5f) * 2f) * Range;

            components[i] = value;
            sum += value * value;
            shift -= Bits;
        }

        components[largest] = Mathf.Sqrt(Mathf.Max(0f, 1f - sum));

        return new Quaternion(components[0], components[1], components[2], components[3]);
    }
}