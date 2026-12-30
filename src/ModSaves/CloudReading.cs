namespace ModSaves;

/// <summary>
/// Whether the Xbox runtime's container list can be taken for the cloud's. The runtime has no word for "not synced":
/// a PC that starts without the cloud lists what it has, and a save set that lives in the cloud looks like one nobody
/// has used. Filled then, it would stand against the real one at the next sync, and one of the two would be lost.
///
/// So the copy asks for every sign there is: the save provider started without an error, and Windows had internet
/// access when it started and has it now. That leaves out more starts than it must, and it is no proof: with internet
/// there and only the Xbox service away, the runtime might still answer without an error. Free of game types.
/// </summary>
public static class CloudReading
{
    /// <summary>NL_NETWORK_CONNECTIVITY_LEVEL_HINT: NetworkConnectivityLevelHintInternetAccess (nldef.h).</summary>
    public const int InternetAccess = 3;

    /// <param name="providerAnswer">What the provider's start answered (an HRESULT), or null when it was not seen.</param>
    /// <param name="internetThen">Windows' connectivity level at that moment, or null when it could not be asked.</param>
    /// <param name="internetNow">The same, now.</param>
    /// <returns>Why the cloud may not have been read, or null when every sign says it was.</returns>
    public static string? Doubt(int? providerAnswer, int? internetThen, int? internetNow)
    {
        if (providerAnswer is not { } answer)
        {
            return "the start of the Xbox save provider was not seen";
        }
        if (answer != 0)
        {
            return $"the Xbox save provider started with 0x{answer:X8}";
        }
        if (internetThen != InternetAccess)
        {
            return $"no internet access when the saves were synced (Windows' level: {internetThen?.ToString() ?? "unknown"})";
        }
        return internetNow == InternetAccess
            ? null
            : $"no internet access now (Windows' level: {internetNow?.ToString() ?? "unknown"})";
    }
}
