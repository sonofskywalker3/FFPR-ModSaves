using System;

namespace ModSaves;

/// <summary>Why the game is closed: it decides what the player is told to do about it.</summary>
public enum StopCause
{
    /// <summary>The settings file is there and cannot be read.</summary>
    SettingsUnreadable,

    /// <summary>A line of the settings file makes BepInEx give up the plugin.</summary>
    SettingsLine,

    /// <summary>The save set's folder leads back to the player's own saves.</summary>
    LinkedFolder,

    /// <summary>The game or BepInEx is not as the plugin needs it.</summary>
    Other,
}

/// <summary>A start that cannot go on, for a reason the player can mend.</summary>
public sealed class StopException : Exception
{
    public StopException(StopCause cause, string message, SettingsFault? fault = null, Exception? inner = null)
        : base(message, inner)
    {
        Cause = cause;
        Fault = fault;
    }

    public StopCause Cause { get; }

    public SettingsFault? Fault { get; }
}
