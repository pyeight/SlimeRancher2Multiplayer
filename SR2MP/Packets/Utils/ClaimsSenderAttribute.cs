using System.Linq.Expressions;
using System.Reflection;

namespace SR2MP.Packets.Utils;

/// <summary>
/// Marks a packet field that says who sent it
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
internal sealed class ClaimsSenderAttribute : Attribute
{
}

internal static class ClaimStamp<T> where T : IPacket
{
    private static readonly Action<T, string>? Setter = Build();

    /// <summary>
    /// Overwrites every sender claim in the packet with the real id
    /// </summary>
    internal static void Apply(T packet, string realId) => Setter?.Invoke(packet, realId);

    private static Action<T, string>? Build()
    {
        if (typeof(T).IsValueType) return null;

        var packet = Expression.Parameter(typeof(T), "packet");
        var value = Expression.Parameter(typeof(string), "value");
        var assignments = new List<Expression>();

        foreach (var field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (field.GetCustomAttribute<ClaimsSenderAttribute>() != null && field.FieldType == typeof(string))
                assignments.Add(Expression.Assign(Expression.Field(packet, field), value));
        }

        foreach (var property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetCustomAttribute<ClaimsSenderAttribute>() != null && property.CanWrite && property.PropertyType == typeof(string))
                assignments.Add(Expression.Assign(Expression.Property(packet, property), value));
        }

        return assignments.Count == 0
            ? null
            : Expression.Lambda<Action<T, string>>(Expression.Block(assignments), packet, value).Compile();
    }
}