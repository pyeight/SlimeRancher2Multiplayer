using System.Text;
using System.Text.RegularExpressions;

namespace SR2MP.Net;

/// <summary>
/// Cleans text from other machines before it's shown or kept
/// </summary>
internal static class Sanitize
{
    internal const int NameLength = 24;
    internal const int ChatLength = 240;

    private static readonly Regex Coloured = new(@"^<color=(#[0-9A-Fa-f]{6}(?:[0-9A-Fa-f]{2})?)>([^<>]*)</color>$", RegexOptions.Compiled);

    /// <summary>
    /// A player's name: plain text of a sensible length, optionally in the colour they chose
    /// </summary>
    internal static string Name(string? name, string fallback = "Player")
    {
        name = (name ?? string.Empty).Trim();

        string? colour = null;
        var text = name;

        var match = Coloured.Match(name);

        if (match.Success)
        {
            colour = match.Groups[1].Value;
            text = match.Groups[2].Value;
        }

        text = Plain(text, NameLength);

        if (text.Length == 0) text = fallback;

        return colour == null ? text : $"<color={colour}>{text}</color>";
    }

    /// <summary>
    /// A player's name with no markup
    /// </summary>
    internal static string PlainName(string? name, string fallback = "Player")
    {
        var clean = Name(name, fallback);
        var match = Coloured.Match(clean);

        return match.Success ? match.Groups[2].Value : clean;
    }

    /// <summary>
    /// A line of chat: plain text, no markup at all, cut to length
    /// </summary>
    internal static string Chat(string? line) => Plain(line ?? string.Empty, ChatLength);

    private static string Plain(string text, int length)
    {
        var builder = new StringBuilder(Math.Min(text.Length, length));
        var space = false;

        foreach (var c in text)
        {
            if (builder.Length >= length) break;
            if (c is '<' or '>') continue;
            if (char.IsControl(c)) continue;

            if (char.IsWhiteSpace(c))
            {
                if (!space && builder.Length > 0) builder.Append(' ');

                space = true;
                continue;
            }

            space = false;
            builder.Append(c);
        }

        return builder.ToString().TrimEnd();
    }
}