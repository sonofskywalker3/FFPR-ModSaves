using System.Collections.Generic;
using FfprShared;

namespace ModSaves;

/// <summary>What the game tells the player about the settings file. Free of game and BepInEx types.</summary>
public static class SettingsMessage
{
    /// <param name="NotUnderstood">{0} the line's number, {1} the line, {2} the save set, {3} the settings file.</param>
    /// <param name="Disagree">The same, and {4} the number of the line it disagrees with.</param>
    /// <param name="OwnSaves">{0} the settings file.</param>
    /// <param name="Unwritable">{0} the settings file.</param>
    /// <param name="BadName">{0} the name on the command line, {1} the save set.</param>
    private sealed record Lines(string NotUnderstood, string Disagree, string OwnSaves, string Unwritable, string BadName);

    private static readonly Dictionary<int, Lines> texts = new()
    {
        [MessageLanguage.En] = new(
            "Mod Saves does not understand line {0} of its settings: {1}\n"
                + "So it copied no saves. Your modded saves are kept apart, in the list \"{2}\".\nPlease correct {3}",
            "Lines {4} and {0} of Mod Saves' settings do not agree. Line {0} says: {1}\n"
                + "So it copied no saves. Your modded saves are kept apart, in the list \"{2}\".\nPlease keep only one of the two lines in {3}",
            "Mod Saves is switched off (SaveSet is empty): the game saves into your own saves.\nThe setting is in {0}",
            "Mod Saves cannot write its settings file, so it cannot remember what it has done.\n"
                + "Your modded saves are kept apart all the same. Please make this file writable:\n{0}",
            "The save set \"{0}\" (-modsaves-saveset) cannot be used: only letters and digits, not \"Slot\" or \"System\".\nYour modded saves are in the list \"{1}\" for now."),
        [MessageLanguage.De] = new(
            "Mod Saves versteht Zeile {0} seiner Einstellungen nicht: {1}\nDarum wurde nichts kopiert. Deine "
                + "Mod-Spielstände bleiben getrennt, in der Liste \"{2}\".\nBitte verbessern: {3}",
            "Zeile {4} und Zeile {0} der Einstellungen von Mod Saves widersprechen sich. Zeile {0}: {1}\nDarum wurde nichts kopiert. "
                + "Deine Mod-Spielstände bleiben getrennt, in der Liste \"{2}\".\nBitte nur eine der beiden Zeilen behalten: {3}",
            "Mod Saves ist ausgeschaltet (SaveSet ist leer): Gespeichert wird in deine eigenen Spielstände.\n"
                + "Die Einstellung steht in {0}",
            "Mod Saves kann seine Einstellungsdatei nicht schreiben und sich nichts merken.\n"
                + "Deine Mod-Spielstände bleiben trotzdem getrennt. Bitte den Schreibschutz entfernen:\n{0}",
            "Der Name \"{0}\" (-modsaves-saveset) geht nicht: nur Buchstaben und Ziffern, nicht \"Slot\" oder \"System\".\nDeine Mod-Spielstände sind diesmal in der Liste \"{1}\"."),
        [MessageLanguage.Fr] = new(
            "Mod Saves ne comprend pas la ligne {0} de ses réglages : {1}\nIl n'a donc rien copié. Vos sauvegardes "
                + "moddées restent à part, dans la liste \"{2}\".\nÀ corriger : {3}",
            "Les lignes {4} et {0} des réglages de Mod Saves se contredisent. Ligne {0} : {1}\nIl n'a donc rien copié. Vos "
                + "sauvegardes moddées restent à part, dans la liste \"{2}\".\nNe gardez qu'une des deux lignes : {3}",
            "Mod Saves est désactivé (SaveSet est vide) : le jeu sauvegarde dans vos propres sauvegardes.\n"
                + "Le réglage est dans {0}",
            "Mod Saves ne peut pas écrire dans son fichier de réglages et ne peut donc rien retenir.\n"
                + "Vos sauvegardes moddées restent à part. Autorisez l'écriture de ce fichier :\n{0}",
            "Le nom \"{0}\" (-modsaves-saveset) ne convient pas : lettres et chiffres seulement, ni \"Slot\" ni \"System\".\nVos sauvegardes moddées sont cette fois dans la liste \"{1}\"."),
        [MessageLanguage.It] = new(
            "Mod Saves non capisce la riga {0} delle sue impostazioni: {1}\nQuindi non ha copiato nulla. I salvataggi "
                + "delle mod restano separati, nella lista \"{2}\".\nDa correggere: {3}",
            "Le righe {4} e {0} delle impostazioni di Mod Saves si contraddicono. Riga {0}: {1}\nQuindi non ha copiato nulla. "
                + "I salvataggi delle mod restano separati, nella lista \"{2}\".\nTieni solo una delle due righe: {3}",
            "Mod Saves è disattivato (SaveSet è vuoto): il gioco salva nei tuoi salvataggi.\nL'impostazione è in {0}",
            "Mod Saves non può scrivere il suo file delle impostazioni e non può ricordare nulla.\n"
                + "I salvataggi delle mod restano comunque separati. Rendi scrivibile questo file:\n{0}",
            "Il nome \"{0}\" (-modsaves-saveset) non va bene: solo lettere e cifre, non \"Slot\" o \"System\".\nI salvataggi delle mod sono per ora nella lista \"{1}\"."),
        [MessageLanguage.Es] = new(
            "Mod Saves no entiende la línea {0} de sus ajustes: {1}\nPor eso no ha copiado nada. Tus partidas con mods "
                + "siguen aparte, en la lista \"{2}\".\nCorrígelo en {3}",
            "Las líneas {4} y {0} de los ajustes de Mod Saves se contradicen. Línea {0}: {1}\nPor eso no ha copiado nada. "
                + "Tus partidas con mods siguen aparte, en la lista \"{2}\".\nDeja solo una de las dos líneas: {3}",
            "Mod Saves está desactivado (SaveSet está vacío): el juego guarda en tus propias partidas.\n"
                + "El ajuste está en {0}",
            "Mod Saves no puede escribir su archivo de ajustes y no puede recordar nada.\n"
                + "Tus partidas con mods siguen aparte. Permite la escritura de este archivo:\n{0}",
            "El nombre \"{0}\" (-modsaves-saveset) no sirve: solo letras y cifras, ni \"Slot\" ni \"System\".\nTus partidas con mods están esta vez en la lista \"{1}\"."),
        [MessageLanguage.Ja] = new(
            "Mod Savesの設定の{0}行目がわかりません：{1}\nそのため、何もコピーしていません。MOD用のデータは「{2}」のリストに分けてあります。\n"
                + "直すファイル：{3}",
            "Mod Savesの設定の{4}行目と{0}行目が食い違っています。{0}行目：{1}\nそのため、何もコピーしていません。MOD用のデータは「{2}」のリストに分けてあります。\n"
                + "どちらか1行だけを残してください：{3}",
            "Mod Savesはオフです（SaveSetが空です）。あなたのセーブデータに保存されます。\n設定の場所：{0}",
            "Mod Savesの設定ファイルに書き込めないため、コピーしたことなどを記録できません。\n"
                + "MOD用のデータは分けてあります。このファイルを書き込めるようにしてください。\n{0}",
            "「{0}」（-modsaves-saveset）は使えません。英字と数字だけで、「Slot」「System」以外にしてください。\n今回、MOD用のデータは「{1}」のリストにあります。"),
    };

    public static string NotUnderstood(int language, SettingsFault fault, string saveSet, string file) =>
        string.Format(
            fault.EarlierLine == 0 ? Pick(language).NotUnderstood : Pick(language).Disagree,
            fault.Line, SafetyStopText.Quote(fault.Text), saveSet, file, fault.EarlierLine);

    public static string OwnSaves(int language, string file) => string.Format(Pick(language).OwnSaves, file);

    public static string Unwritable(int language, string file) => string.Format(Pick(language).Unwritable, file);

    public static string BadName(int language, string name, string saveSet) =>
        string.Format(Pick(language).BadName, SafetyStopText.Quote(name), saveSet);

    private static Lines Pick(int language) => MessageLanguage.Pick(texts, language);
}
