using Il2CppMonomiPark.SlimeRancher.Dialogue.CommStation;
using SR2MP.Packets.World;

namespace SR2MP.Shared.Managers;

internal static class NetworkConversationManager
{
    private static Dictionary<string, FixedConversation>? conversationsByName;

    private static bool IsAlive<T>(T? obj) where T : Object
        => obj?.WasCollected == false && obj;

    private static Dictionary<string, FixedConversation> ConversationsByName
    {
        get
        {
            if (conversationsByName?.Values.All(IsAlive) == true)
                return conversationsByName;

            conversationsByName = new Dictionary<string, FixedConversation>();
            foreach (var conversation in Resources.FindObjectsOfTypeAll<FixedConversation>())
            {
                if (!IsAlive(conversation))
                    continue;
                conversationsByName[conversation.name] = conversation;
            }

            return conversationsByName;
        }
    }

    internal static void InvalidateCache() => conversationsByName = null;

    private static FixedConversation? FindConversation(string name)
    {
        if (ConversationsByName.TryGetValue(name, out var conversation) && IsAlive(conversation))
            return conversation;

        InvalidateCache();

        return ConversationsByName.TryGetValue(name, out conversation) && IsAlive(conversation)
            ? conversation
            : null;
    }
    
    internal static void SendConversationPlayed(string conversationName)
        => Main.SendToAllOrServer(new ConversationPlayedPacket { ConversationName = conversationName });
    
    internal static void ApplyConversationPlayed(string conversationName)
    {
        var conversation = FindConversation(conversationName);
        if (conversation?.HasBeenPlayed() != false)
            return;

        HandlingPacket = true;
        try { conversation.RecordPlayed(); }
        finally { HandlingPacket = false; }
    }
    
    internal static List<string?> GetPlayedConversations()
    {
        InvalidateCache();

        var names = new List<string?>();

        foreach (var (name, conversation) in ConversationsByName)
        {
            if (!IsAlive(conversation))
                continue;
            if (conversation.HasBeenPlayed())
                names.Add(name);
        }

        return names;
    }
}