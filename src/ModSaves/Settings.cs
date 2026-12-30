using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ModSaves;

/// <summary>
/// The settings file, read and written by the plugin itself. BepInEx reads it in the plugin's base constructor, where a
/// file it cannot take ends the plugin without a word (see <see cref="Guard"/>), and it empties the file before it writes.
/// Here a change goes into a new file that takes the old one's place, so a write cut short loses nothing. A file that
/// cannot be written stops nothing: the settings are then those that were read, or the defaults.
/// Free of game and BepInEx types.
/// </summary>
public sealed class Settings
{
    private const string NewSuffix = ".new";

    private readonly object gate = new();
    private readonly string path;
    private readonly string[] head;

    /// <summary>
    /// The file's, or the default when it has no usable name. Empty (the player's own saves) only from a file without
    /// any fault: beside one, an empty name may be part of the mistake, and is no choice.
    /// </summary>
    public string SaveSet { get; }

    public string Copy { get; }

    /// <summary>The first line nobody understands, or null.</summary>
    public SettingsFault? Fault { get; }

    /// <summary>Why something that was to be written into the file could not be, or null.</summary>
    public string? Unwritable { get; private set; }

    /// <param name="head">The lines a new file begins with.</param>
    /// <exception cref="StopException">The file cannot be read, or BepInEx would throw for it.</exception>
    public Settings(string path, string defaultSaveSet, params string[] head)
    {
        this.path = path;
        this.head = head;
        SettingsReading reading;
        try
        {
            reading = SettingsText.Read(Lines() ?? Array.Empty<string>());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new StopException(StopCause.SettingsUnreadable, e.Message, inner: e);
        }
        if (reading.Faults.FirstOrDefault(fault => fault.StopsBepInEx) is { } fatal)
        {
            throw new StopException(StopCause.SettingsLine, $"line {fatal.Line} of {path}: {fatal.Text}", fatal);
        }
        Fault = reading.Faults.FirstOrDefault();
        bool chosen = reading.SaveSet != null && (reading.SaveSet.Length > 0 || Fault == null);
        SaveSet = chosen ? reading.SaveSet! : defaultSaveSet;
        Copy = reading.CopyOwnSaves ?? CopySetting.Auto;
        if (Fault == null && (reading.SaveSet == null || reading.CopyOwnSaves == null))
        {
            // A file with a line to mend stays as the player wrote it.
            Write((SettingsText.SaveSet, SaveSet), (SettingsText.CopyOwnSaves, Copy));
        }
    }

    /// <summary>Changes CopyOwnSaves in the file. False when the file cannot be written.</summary>
    public bool SetCopy(string value) => Write((SettingsText.CopyOwnSaves, value));

    /// <summary>The file's lines, or null when there is no file.</summary>
    private string[]? Lines()
    {
        try
        {
            return File.ReadAllLines(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private bool Write(params (string Key, string Value)[] settings)
    {
        lock (gate)
        {
            string part = path + NewSuffix;
            try
            {
                // read again: the player may have changed the file since the start
                IReadOnlyList<string> lines = Lines() ?? head;
                foreach ((string key, string value) in settings)
                {
                    lines = SettingsText.With(lines, key, value);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllLines(part, lines);
                File.Move(part, path, overwrite: true);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Unwritable = e.Message;
                TryDelete(part);
                return false;
            }
        }
    }

    private static void TryDelete(string part)
    {
        try
        {
            File.Delete(part);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Left lying beside the settings: nothing reads it, and the next write replaces it.
        }
    }
}
