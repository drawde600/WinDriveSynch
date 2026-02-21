using Core.Models;

namespace Core.Utilities;

/// <summary>Sorts SyncFileRecords ascending by FileSize (smallest first within a node).</summary>
public class FileSizeComparer : IComparer<SyncFileRecord>
{
    public static readonly FileSizeComparer Instance = new();

    public int Compare(SyncFileRecord? x, SyncFileRecord? y)
    {
        if (x is null && y is null) return 0;
        if (x is null) return -1;
        if (y is null) return 1;
        return x.FileSize.CompareTo(y.FileSize);
    }
}
