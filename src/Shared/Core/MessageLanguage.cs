using System.Collections.Generic;

namespace FfprShared;

/// <summary>The languages the plugins' own messages are written in, by FF1 PR's number for each
/// (<c>Last.Data.Parameters.Language</c>). The game's six other languages get the English text.</summary>
internal static class MessageLanguage
{
    internal const int Ja = 1, En = 2, Fr = 3, It = 4, De = 5, Es = 6;

    internal static T Pick<T>(IReadOnlyDictionary<int, T> texts, int language) =>
        texts.TryGetValue(language, out T? text) ? text : texts[En];
}
