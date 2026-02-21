using System.Security.Cryptography;

namespace Core.Utilities;

public static class Md5Helper
{
    private const int ChunkSize = 65536; // 64 KB

    /// <summary>Computes the MD5 hash of a file at the given path, reading it as a stream.</summary>
    public static string ComputeHash(string filePath)
    {
        using var md5 = MD5.Create();
        using var stream = File.OpenRead(filePath);
        return HashStream(md5, stream);
    }

    /// <summary>Computes the MD5 hash of an already-open stream (e.g., received file before save).</summary>
    public static string ComputeHash(Stream stream)
    {
        using var md5 = MD5.Create();
        return HashStream(md5, stream);
    }

    /// <summary>
    /// Finalises an in-progress incremental MD5 computation.
    /// Call after using MD5.TransformBlock during receive and before this method.
    /// </summary>
    public static string FinaliseIncrementalHash(MD5 md5)
    {
        md5.TransformFinalBlock([], 0, 0);
        return Convert.ToHexString(md5.Hash!).ToLowerInvariant();
    }

    private static string HashStream(MD5 md5, Stream stream)
    {
        byte[] buffer = new byte[ChunkSize];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            md5.TransformBlock(buffer, 0, read, null, 0);
        md5.TransformFinalBlock([], 0, 0);
        return Convert.ToHexString(md5.Hash!).ToLowerInvariant();
    }
}
