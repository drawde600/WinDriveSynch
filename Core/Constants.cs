namespace Core;

public static class Constants
{
    public const int TcpPort = 54321;

    public const string SynchExtension = ".synch";

    public const int BackupRetentionDays = 7;

    public static readonly string[] DefaultIgnorePatterns =
    [
        "Thumbs.db",
        "desktop.ini",
        "*.tmp",
        "*.temp",
        ".DS_Store",
        "~$*",
        "*.lnk"
    ];
}
