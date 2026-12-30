using System;
using System.Collections.Generic;
using FfprShared;

namespace ModSaves;

/// <summary>What <see cref="SafetyStop"/> tells the player: what happened, how to mend it, and how to play on without
/// Mod Saves. Free of game and BepInEx types.</summary>
public static class SafetyStopText
{
    /// <summary>When no text can be made: better this than none.</summary>
    public const string Plain =
        "Mod Saves could not keep your modded saves apart from your own saves, so it closes the game before anything is "
        + "saved. Your own saves have not been changed. To play without Mod Saves, take ModSaves.dll out of BepInEx\\plugins. "
        + "Modded play then saves into your own saves again.";

    private const int LongestQuote = 80;

    /// <param name="Unreadable">{0} the settings file, {1} Windows' reason.</param>
    /// <param name="Line">{0} the settings file, {1} the line's number, {2} the line.</param>
    /// <param name="Other">{0} the reason, {1} the log.</param>
    /// <param name="Without">{0} the plugin's file.</param>
    /// <param name="Linked">{0} the save set's folder.</param>
    private sealed record Texts(string Closed, string Unreadable, string Line, string Other, string Without, string Linked);

    private static readonly Dictionary<int, Texts> texts = new()
    {
        [MessageLanguage.En] = new(
            "Mod Saves could not keep your modded saves apart from your own saves, so it closes the game before anything "
                + "is saved. Your own saves have not been changed.",
            "WHAT HAPPENED\nMod Saves cannot read its settings file:\n{0}\n({1})\n\nWHAT TO DO\nClose any program that has "
                + "this file open, or restart the PC, and start the game again. If that does not help, delete the file: "
                + "Mod Saves makes a new one. If you had given SaveSet a name of your own, write it in again, or your "
                + "modded saves will not be listed.",
            "WHAT HAPPENED\nMod Saves cannot read line {1} of its settings file:\n{2}\n\nWHAT TO DO\nCorrect that line in\n{0}\n"
                + "and start the game again. Each setting has a line of its own below the line [Saves], and its name has "
                + "no quotes or brackets, for example:\nCopyOwnSaves = Yes",
            "WHAT HAPPENED\n{0}\n\nWHAT TO DO\nThis can happen after an update of the game or of BepInEx. Look for a newer "
                + "version of Mod Saves. More about the fault is in {1}.",
            "TO PLAY WITHOUT MOD SAVES\nTake this file out of the game's folder:\n{0}\nCareful: modded play then saves into "
                + "your own saves again.",
            "WHAT HAPPENED\nThe folder for your modded saves is only a link to the folder of your own saves:\n{0}\n\nWHAT TO DO\nRemove the link (not the folder it leads to) and start the game again."),
        [MessageLanguage.De] = new(
            "Mod Saves konnte deine Mod-Spielstände nicht von deinen eigenen trennen und schließt deshalb das Spiel, bevor "
                + "etwas gespeichert wird. Deine eigenen Spielstände wurden nicht verändert.",
            "WAS IST PASSIERT\nMod Saves kann seine Einstellungsdatei nicht lesen:\n{0}\n({1})\n\nWAS DU TUN KANNST\nSchließe "
                + "jedes Programm, das diese Datei geöffnet hat, oder starte den PC neu, und starte dann das Spiel noch "
                + "einmal. Hilft das nicht, lösche die Datei: Mod Saves legt eine neue an. Hattest du bei SaveSet einen "
                + "eigenen Namen, trage ihn wieder ein, sonst fehlen deine Mod-Spielstände in der Liste.",
            "WAS IST PASSIERT\nMod Saves kann Zeile {1} seiner Einstellungsdatei nicht lesen:\n{2}\n\nWAS DU TUN KANNST\n"
                + "Verbessere diese Zeile in\n{0}\nund starte das Spiel noch einmal. Jede Einstellung steht in einer eigenen "
                + "Zeile unter der Zeile [Saves], ihr Name ohne Anführungszeichen und Klammern, zum Beispiel:\n"
                + "CopyOwnSaves = Yes",
            "WAS IST PASSIERT\n{0}\n\nWAS DU TUN KANNST\nDas kann nach einem Update des Spiels oder von BepInEx passieren. "
                + "Suche nach einer neueren Version von Mod Saves. Mehr über den Fehler steht in {1}.",
            "OHNE MOD SAVES SPIELEN\nNimm diese Datei aus dem Ordner des Spiels heraus:\n{0}\nVorsicht: Mit Mods wird dann "
                + "wieder in deine eigenen Spielstände gespeichert.",
            "WAS IST PASSIERT\nDer Ordner für deine Mod-Spielstände ist nur eine Verknüpfung zum Ordner deiner eigenen:\n{0}\n\nWAS DU TUN KANNST\nEntferne die Verknüpfung (nicht den Ordner, zu dem sie führt) und starte das Spiel noch einmal."),
        [MessageLanguage.Fr] = new(
            "Mod Saves n'a pas pu séparer vos sauvegardes moddées des vôtres et ferme donc le jeu avant toute sauvegarde. Vos "
                + "propres sauvegardes n'ont pas été modifiées.",
            "CE QUI S'EST PASSÉ\nMod Saves ne peut pas lire son fichier de réglages :\n{0}\n({1})\n\nQUE FAIRE\nFermez tout "
                + "programme qui a ouvert ce fichier, ou redémarrez le PC, puis relancez le jeu. Si cela ne suffit pas, "
                + "supprimez le fichier : Mod Saves en crée un nouveau. Si vous aviez donné un autre nom à SaveSet, "
                + "réécrivez-le, sinon vos sauvegardes moddées n'apparaîtront pas dans la liste.",
            "CE QUI S'EST PASSÉ\nMod Saves ne peut pas lire la ligne {1} de son fichier de réglages :\n{2}\n\nQUE FAIRE\nCorrigez "
                + "cette ligne dans\n{0}\npuis relancez le jeu. Chaque réglage a sa propre ligne sous la ligne [Saves], et son "
                + "nom s'écrit sans guillemets ni crochets, par exemple :\nCopyOwnSaves = Yes",
            "CE QUI S'EST PASSÉ\n{0}\n\nQUE FAIRE\nCela peut arriver après une mise à jour du jeu ou de BepInEx. Cherchez une "
                + "version plus récente de Mod Saves. L'erreur est décrite dans {1}.",
            "POUR JOUER SANS MOD SAVES\nRetirez ce fichier du dossier du jeu :\n{0}\nAttention : le jeu moddé sauvegarde alors de "
                + "nouveau dans vos propres sauvegardes.",
            "CE QUI S'EST PASSÉ\nLe dossier de vos sauvegardes moddées n'est qu'un lien vers celui de vos propres sauvegardes :\n{0}\n\nQUE FAIRE\nSupprimez le lien (pas le dossier où il mène), puis relancez le jeu."),
        [MessageLanguage.It] = new(
            "Mod Saves non ha potuto separare i salvataggi delle mod dai tuoi, quindi chiude il gioco prima che qualcosa venga "
                + "salvato. I tuoi salvataggi non sono stati modificati.",
            "CHE COSA È SUCCESSO\nMod Saves non può leggere il suo file delle impostazioni:\n{0}\n({1})\n\nCHE COSA FARE\nChiudi "
                + "ogni programma che ha aperto questo file, o riavvia il PC, poi avvia di nuovo il gioco. Se non basta, "
                + "elimina il file: Mod Saves ne crea uno nuovo. Se avevi dato un tuo nome a SaveSet, riscrivilo, "
                + "altrimenti i salvataggi delle mod non saranno nella lista.",
            "CHE COSA È SUCCESSO\nMod Saves non può leggere la riga {1} del suo file delle impostazioni:\n{2}\n\nCHE COSA FARE\n"
                + "Correggi questa riga in\n{0}\ne avvia di nuovo il gioco. Ogni impostazione ha una riga propria sotto la riga "
                + "[Saves] e il suo nome è senza virgolette né parentesi, per esempio:\nCopyOwnSaves = Yes",
            "CHE COSA È SUCCESSO\n{0}\n\nCHE COSA FARE\nPuò succedere dopo un aggiornamento del gioco o di BepInEx. Cerca una "
                + "versione più recente di Mod Saves. L'errore è descritto in {1}.",
            "PER GIOCARE SENZA MOD SAVES\nTogli questo file dalla cartella del gioco:\n{0}\nAttenzione: con le mod si salva allora "
                + "di nuovo nei tuoi salvataggi.",
            "CHE COSA È SUCCESSO\nLa cartella dei salvataggi delle mod è solo un collegamento a quella dei tuoi salvataggi:\n{0}\n\nCHE COSA FARE\nRimuovi il collegamento (non la cartella a cui porta) e avvia di nuovo il gioco."),
        [MessageLanguage.Es] = new(
            "Mod Saves no ha podido separar las partidas con mods de las tuyas, así que cierra el juego antes de que se guarde "
                + "nada. Tus propias partidas no han cambiado.",
            "QUÉ HA PASADO\nMod Saves no puede leer su archivo de ajustes:\n{0}\n({1})\n\nQUÉ HACER\nCierra cualquier programa que "
                + "tenga abierto este archivo, o reinicia el PC, y vuelve a iniciar el juego. Si no basta, borra el archivo: "
                + "Mod Saves crea uno nuevo. Si le habías dado otro nombre a SaveSet, escríbelo de nuevo o tus partidas con "
                + "mods no saldrán en la lista.",
            "QUÉ HA PASADO\nMod Saves no puede leer la línea {1} de su archivo de ajustes:\n{2}\n\nQUÉ HACER\nCorrige esa línea en\n"
                + "{0}\ny vuelve a iniciar el juego. Cada ajuste tiene su propia línea debajo de la línea [Saves], y su nombre va "
                + "sin comillas ni corchetes, por ejemplo:\nCopyOwnSaves = Yes",
            "QUÉ HA PASADO\n{0}\n\nQUÉ HACER\nPuede ocurrir tras una actualización del juego o de BepInEx. Busca una versión más "
                + "reciente de Mod Saves. El fallo se describe en {1}.",
            "PARA JUGAR SIN MOD SAVES\nQuita este archivo de la carpeta del juego:\n{0}\nCuidado: al jugar con mods se vuelve a "
                + "guardar en tus propias partidas.",
            "QUÉ HA PASADO\nLa carpeta de tus partidas con mods es solo un enlace a la de tus propias partidas:\n{0}\n\nQUÉ HACER\nQuita el enlace (no la carpeta a la que lleva) y vuelve a iniciar el juego."),
        [MessageLanguage.Ja] = new(
            "Mod Savesは、MOD用のセーブデータをあなたのセーブデータと分けられないため、何かがセーブされる前にゲームを終了します。"
                + "あなたのセーブデータは変更されていません。",
            "【原因】\nMod Savesの設定ファイルを読み込めません。\n{0}\n（{1}）\n\n【対処】\nこのファイルを開いているプログラムを閉じるか、"
                + "PCを再起動してから、もう一度ゲームを起動してください。直らない場合は、このファイルを削除してください。Mod Savesが新しく作ります。"
                + "SaveSetに自分で付けた名前があった場合は、もう一度書いてください。書かないと、MOD用のセーブデータがリストに出ません。",
            "【原因】\nMod Savesの設定ファイルの{1}行目を読み込めません。\n{2}\n\n【対処】\n次のファイルのその行を直してから、もう一度ゲームを"
                + "起動してください。\n{0}\n設定は[Saves]の行より下に、1行に1つずつ書きます。名前に引用符やかっこは付けません。例：\n"
                + "CopyOwnSaves = Yes",
            "【原因】\n{0}\n\n【対処】\nゲームやBepInExの更新後に起こることがあります。Mod Savesの新しいバージョンを確認してください。"
                + "詳しい内容は{1}に書かれています。",
            "【Mod Savesなしで遊ぶには】\n次のファイルをゲームのフォルダーから取り出してください。\n{0}\n"
                + "注意：その場合、MODで遊んだデータは、またあなたのセーブデータに保存されます。",
            "【原因】\nMOD用のセーブデータのフォルダーが、あなたのセーブデータのフォルダーへのリンクになっています。\n{0}\n\n【対処】\nリンクだけを削除し（リンク先のフォルダーは削除しないでください）、もう一度ゲームを起動してください。"),
    };

    // Windows' primary language numbers (winnt.h, LANG_*)
    private static readonly Dictionary<int, int> windows = new()
    {
        [0x11] = MessageLanguage.Ja,
        [0x0C] = MessageLanguage.Fr,
        [0x10] = MessageLanguage.It,
        [0x07] = MessageLanguage.De,
        [0x0A] = MessageLanguage.Es,
    };

    public static string For(int language, Exception why, string settingsFile, string pluginFile, string logFile)
    {
        Texts t = MessageLanguage.Pick(texts, language);
        string cause = why switch
        {
            StopException { Cause: StopCause.SettingsUnreadable } => string.Format(t.Unreadable, settingsFile, why.Message),
            StopException { Cause: StopCause.SettingsLine, Fault: { } fault } =>
                string.Format(t.Line, settingsFile, fault.Line, Quote(fault.Text)),
            StopException { Cause: StopCause.LinkedFolder } => string.Format(t.Linked, why.Message),
            _ => string.Format(t.Other, FirstLine(why.GetBaseException().Message), logFile),
        };
        return $"{t.Closed}\n\n{cause}\n\n{string.Format(t.Without, pluginFile)}";
    }

    /// <summary>The game is not far enough to say its language, so Windows' own is used.</summary>
    public static int FromWindows(int primaryLanguage) => windows.TryGetValue(primaryLanguage, out int ours) ? ours : MessageLanguage.En;

    /// <summary>A line of the settings file, cut where it would fill the message.</summary>
    internal static string Quote(string line) => line.Length <= LongestQuote ? line : line[..LongestQuote] + "...";

    private static string FirstLine(string text) => text.Split('\n')[0].Trim();
}
