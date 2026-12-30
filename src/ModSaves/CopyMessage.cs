using System;
using System.Collections.Generic;
using System.Linq;
using FfprShared;

namespace ModSaves;

/// <summary>
/// What a copy tells the player in the game: what came, what was left alone because the save set already had it,
/// what could not be copied, or why nothing was. Four lines at most: more would reach the party. Free of game and
/// BepInEx types.
/// </summary>
public static class CopyMessage
{
    /// <param name="Shared">What the container "System" holds: the autosave, the settings and the bestiary.</param>
    private sealed record Lines(
        string Copied, string CopiedSome, string OnlyShared, string NoneCopied, string InUse, string LeftOut, string Failed,
        string SetInUse, string CloudNotRead,
        string File, string QuickSave, string Shared, string Achievements, string Other, string Comma);

    // File, Quick Save, Autosave and Bestiary in the game's own words (MSG_SYSTEM_107, 191, 190, 179)
    private static readonly Dictionary<int, Lines> texts = new()
    {
        [MessageLanguage.En] = new(
            "Mod Saves copied your own saves into the modded list.",
            "Copied from your own saves into the modded list: ",
            "Mod Saves copied only your autosave, settings and bestiary into the modded list.",
            "Mod Saves copied none of your own saves into the modded list.",
            "Already in use there, and left as it was: ",
            "Not copied, and tried again at the next start: ",
            "Mod Saves could not copy your own saves.\nIt tries again at the next start.",
            "The modded list already has saves, so Mod Saves did not copy your own into it.\n"
                + "To have its empty places filled, write CopyOwnSaves = Yes in the settings of Mod Saves.",
            "Mod Saves has not copied your own saves yet: it could not check the Xbox cloud.\n"
                + "It tries again at the next start with internet.",
            "File", "Quick Save", "Autosave with settings and bestiary", "achievement progress", "other files", ", "),
        [MessageLanguage.De] = new(
            "Mod Saves hat deine eigenen Spielstände in die Mod-Liste kopiert.",
            "Von deinen eigenen Spielständen in die Mod-Liste kopiert: ",
            "Mod Saves hat nur deinen automatischen Spielstand, Einstellungen und Bestiarium in die Mod-Liste kopiert.",
            "Mod Saves hat keinen deiner eigenen Spielstände in die Mod-Liste kopiert.",
            "Dort schon belegt und unverändert gelassen: ",
            "Nicht kopiert, neuer Versuch beim nächsten Start: ",
            "Mod Saves konnte deine eigenen Spielstände nicht kopieren.\nBeim nächsten Start wird es wieder versucht.",
            "In der Mod-Liste gibt es schon Spielstände, darum hat Mod Saves deine eigenen nicht hineinkopiert.\n"
                + "Um die leeren Plätze zu füllen, CopyOwnSaves = Yes in die Einstellungen von Mod Saves schreiben.",
            "Mod Saves hat deine eigenen Spielstände noch nicht kopiert: Die Xbox-Cloud war nicht zu prüfen.\n"
                + "Beim nächsten Start mit Internet wird es wieder versucht.",
            "Spielstand", "Schnellspeicherstand", "Automatischer Spielstand mit Einstellungen und Bestiarium",
            "Erfolge", "andere Dateien", ", "),
        [MessageLanguage.Fr] = new(
            "Mod Saves a copié vos propres sauvegardes dans la liste moddée.",
            "Copié de vos propres sauvegardes dans la liste moddée : ",
            "Mod Saves n'a copié que la sauvegarde automatique, la configuration et le bestiaire dans la liste moddée.",
            "Mod Saves n'a copié aucune de vos propres sauvegardes dans la liste moddée.",
            "Déjà utilisé dans cette liste et laissé tel quel : ",
            "Non copié, nouvel essai au prochain démarrage : ",
            "Mod Saves n'a pas pu copier vos propres sauvegardes.\nNouvel essai au prochain démarrage.",
            "La liste moddée contient déjà des sauvegardes : Mod Saves n'y a pas copié les vôtres.\n"
                + "Pour remplir ses places vides, écrivez CopyOwnSaves = Yes dans les réglages de Mod Saves.",
            "Mod Saves n'a pas encore copié vos propres sauvegardes : impossible de vérifier le cloud Xbox.\n"
                + "Nouvel essai au prochain démarrage avec Internet.",
            "Fichier", "Sauvegarde rapide", "Sauvegarde automatique avec configuration et bestiaire",
            "succès", "autres fichiers", ", "),
        [MessageLanguage.It] = new(
            "Mod Saves ha copiato i tuoi salvataggi nella lista delle mod.",
            "Copiato dai tuoi salvataggi nella lista delle mod: ",
            "Mod Saves ha copiato solo salvataggio automatico, configurazione e bestiario nella lista delle mod.",
            "Mod Saves non ha copiato nessuno dei tuoi salvataggi nella lista delle mod.",
            "Già in uso in quella lista e lasciato com'era: ",
            "Non copiato, nuovo tentativo al prossimo avvio: ",
            "Mod Saves non ha potuto copiare i tuoi salvataggi.\nRiproverà al prossimo avvio.",
            "La lista delle mod ha già dei salvataggi, quindi Mod Saves non vi ha copiato i tuoi.\n"
                + "Per riempire i posti vuoti, scrivi CopyOwnSaves = Yes nelle impostazioni di Mod Saves.",
            "Mod Saves non ha ancora copiato i tuoi salvataggi: non ha potuto controllare il cloud Xbox.\n"
                + "Riproverà al prossimo avvio con Internet.",
            "Salvataggio", "Salvataggio rapido", "Salvataggio automatico con configurazione e bestiario",
            "obiettivi", "altri file", ", "),
        [MessageLanguage.Es] = new(
            "Mod Saves ha copiado tus propias partidas en la lista con mods.",
            "Copiado de tus propias partidas a la lista con mods: ",
            "Mod Saves solo ha copiado el autoguardado, la configuración y el bestiario en la lista con mods.",
            "Mod Saves no ha copiado ninguna de tus propias partidas en la lista con mods.",
            "Ya en uso en esa lista y sin cambios: ",
            "Sin copiar; se intentará de nuevo la próxima vez: ",
            "Mod Saves no ha podido copiar tus propias partidas.\nLo intentará de nuevo la próxima vez.",
            "La lista con mods ya tiene partidas, así que Mod Saves no ha copiado las tuyas en ella.\n"
                + "Para llenar sus espacios vacíos, escribe CopyOwnSaves = Yes en los ajustes de Mod Saves.",
            "Mod Saves aún no ha copiado tus propias partidas: no ha podido comprobar la nube de Xbox.\n"
                + "Lo intentará de nuevo la próxima vez que haya internet.",
            "Archivo", "Guardado rápido", "Autoguardado con configuración y bestiario",
            "logros", "otros archivos", ", "),
        [MessageLanguage.Ja] = new(
            "Mod Savesが、あなたのセーブデータをMOD用のリストにコピーしました。",
            "あなたのセーブデータからMOD用のリストにコピーしたもの：",
            "Mod Savesは、オートセーブ、コンフィグ、モンスター図鑑だけをMOD用のリストにコピーしました。",
            "Mod Savesは、あなたのセーブデータをコピーしませんでした。",
            "MOD用のリストで使用中のため、そのまま残したもの：",
            "コピーできず、次回の起動時にもう一度試すもの：",
            "Mod Savesは、あなたのセーブデータをコピーできませんでした。\n次回の起動時にもう一度試します。",
            "MOD用のリストにはすでにデータがあるため、あなたのセーブデータはコピーしていません。\n"
                + "空いている場所にコピーするには、Mod Savesの設定にCopyOwnSaves = Yesと書いてください。",
            "Xboxクラウドを確認できないため、あなたのセーブデータはまだコピーしていません。\n"
                + "次にインターネットに接続して起動した時に、もう一度試します。",
            "データ", "中断セーブ", "オートセーブ（コンフィグ、モンスター図鑑を含む）", "実績の進行状況", "その他のファイル", "、"),
    };

    /// <summary>
    /// The message, or null when there is nothing to say. No own saves is such a case: the offer stays, and a
    /// message would come back at every start.
    /// </summary>
    public static string? Text(CopyResult result, int language)
    {
        Lines lines = MessageLanguage.Pick(texts, language);
        switch (result.Outcome)
        {
            case CopyOutcome.NothingFound:
                return null;
            case CopyOutcome.SetInUse:
                return lines.SetInUse;
            case CopyOutcome.CloudNotRead:
                return lines.CloudNotRead;
            case CopyOutcome.Failed:
                return lines.Failed;
        }
        // The achievements' progress is nothing the player sees in a save list: named only when it was left out.
        List<string> copied = Visible(result.Copied), occupied = Visible(result.Occupied);
        if (copied.Count == 0 && occupied.Count == 0 && result.LeftOut.Count == 0)
        {
            return null;
        }
        bool all = occupied.Count == 0 && result.LeftOut.Count == 0;
        string text =
            copied.Count == 0 ? lines.NoneCopied
            : copied.All(SaveFileNames.IsWrittenByTheGame) ? lines.OnlyShared
            : all ? lines.Copied
            : lines.CopiedSome + Names(copied, lines);
        if (occupied.Count > 0)
        {
            text += $"\n{lines.InUse}{Names(occupied, lines)}";
        }
        if (result.LeftOut.Count > 0)
        {
            text += $"\n{lines.LeftOut}{Names(result.LeftOut.Select(unit => unit.Name), lines)}";
        }
        return text;
    }

    private static List<string> Visible(IEnumerable<string> units) =>
        units.Where(unit => SaveFileNames.Plain(unit) != SaveFileNames.Achievements).ToList();

    /// <summary>"File 1-3, 7, Quick Save". Units with a name nobody knows are "other files".</summary>
    private static string Names(IEnumerable<string> units, Lines lines)
    {
        List<string> names = units.Select(SaveFileNames.Plain).Distinct().ToList();
        List<int> files = names.Select(SaveFileNames.FileNumber).Where(n => n > 0).OrderBy(n => n).ToList();
        var parts = new List<string>();
        if (files.Count > 0)
        {
            parts.Add($"{lines.File} {Ranges(files, lines.Comma)}");
        }
        int known = files.Count;
        foreach ((string name, string word) in new[]
        {
            (SaveFileNames.QuickSave, lines.QuickSave),
            (SaveFileNames.System, lines.Shared),
            (SaveFileNames.Achievements, lines.Achievements),
        })
        {
            if (names.Contains(name))
            {
                parts.Add(word);
                known++;
            }
        }
        if (known < names.Count)
        {
            parts.Add(lines.Other);
        }
        return string.Join(lines.Comma, parts);
    }

    private static string Ranges(IEnumerable<int> sorted, string comma)
    {
        var runs = new List<(int First, int Last)>();
        foreach (int n in sorted)
        {
            if (runs.Count > 0 && runs[^1].Last == n - 1)
            {
                runs[^1] = (runs[^1].First, n);
            }
            else
            {
                runs.Add((n, n));
            }
        }
        return string.Join(comma, runs.Select(r => r.First == r.Last ? $"{r.First}" : $"{r.First}-{r.Last}"));
    }
}
