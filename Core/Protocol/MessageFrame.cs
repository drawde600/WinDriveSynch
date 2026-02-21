using System.Net.Sockets;
using System.Text;

namespace Core.Protocol;

public static class MessageFrame
{
    private const int ChunkSize = 65536; // 64 KB

    /// <summary>Writes a control message (JSON string) with a 4-byte little-endian length prefix.</summary>
    public static void WriteMessage(NetworkStream stream, string json)
    {
        byte[] payload = Encoding.UTF8.GetBytes(json);
        byte[] lengthBytes = BitConverter.GetBytes(payload.Length);
        stream.Write(lengthBytes, 0, 4);
        stream.Write(payload, 0, payload.Length);
        stream.Flush();
    }

    /// <summary>Reads a length-prefixed message and returns the JSON string.</summary>
    public static string ReadMessage(NetworkStream stream)
    {
        byte[] lengthBytes = ReadExact(stream, 4);
        int length = BitConverter.ToInt32(lengthBytes, 0);
        byte[] payload = ReadExact(stream, length);
        return Encoding.UTF8.GetString(payload);
    }

    /// <summary>
    /// Writes a FILE_DATA frame: [4-byte outer length][4-byte header JSON length][header JSON bytes][raw file bytes].
    /// Reports progress via the optional progress callback (bytes sent so far).
    /// </summary>
    public static void WriteFileFrame(NetworkStream stream, string headerJson, Stream fileData, long fileSize, IProgress<long>? progress = null)
    {
        byte[] headerBytes = Encoding.UTF8.GetBytes(headerJson);
        int outerLength = 4 + headerBytes.Length + (int)fileSize;

        stream.Write(BitConverter.GetBytes(outerLength), 0, 4);
        stream.Write(BitConverter.GetBytes(headerBytes.Length), 0, 4);
        stream.Write(headerBytes, 0, headerBytes.Length);

        byte[] buffer = new byte[ChunkSize];
        long bytesSent = 0;
        int read;
        while ((read = fileData.Read(buffer, 0, buffer.Length)) > 0)
        {
            stream.Write(buffer, 0, read);
            bytesSent += read;
            progress?.Report(bytesSent);
        }
        stream.Flush();
    }

    /// <summary>
    /// Reads the outer length prefix and header JSON from a FILE_DATA frame.
    /// Returns (headerJson, remaining file data byte count).
    /// The caller must then read exactly fileDataLength bytes from the stream.
    /// </summary>
    public static (string HeaderJson, long FileDataLength) ReadFileHeader(NetworkStream stream)
    {
        byte[] outerLenBytes = ReadExact(stream, 4);
        int outerLength = BitConverter.ToInt32(outerLenBytes, 0);

        byte[] headerLenBytes = ReadExact(stream, 4);
        int headerLength = BitConverter.ToInt32(headerLenBytes, 0);

        byte[] headerBytes = ReadExact(stream, headerLength);
        string headerJson = Encoding.UTF8.GetString(headerBytes);

        long fileDataLength = outerLength - 4 - headerLength;
        return (headerJson, fileDataLength);
    }

    /// <summary>Reads exactly count bytes from the stream, blocking until available.</summary>
    public static byte[] ReadExact(NetworkStream stream, int count)
    {
        byte[] buffer = new byte[count];
        int offset = 0;
        while (offset < count)
        {
            int read = stream.Read(buffer, offset, count - offset);
            if (read == 0)
                throw new EndOfStreamException("Connection closed before all bytes were received.");
            offset += read;
        }
        return buffer;
    }

    /// <summary>
    /// Reads exactly byteCount bytes from stream, writing to destination and computing MD5 incrementally.
    /// Returns the incremental MD5 state via the provided MD5 instance (caller must call TransformFinalBlock).
    /// </summary>
    public static void ReadFileData(NetworkStream stream, Stream destination, long byteCount, System.Security.Cryptography.MD5 md5)
    {
        byte[] buffer = new byte[ChunkSize];
        long remaining = byteCount;
        while (remaining > 0)
        {
            int toRead = (int)Math.Min(buffer.Length, remaining);
            int read = stream.Read(buffer, 0, toRead);
            if (read == 0)
                throw new EndOfStreamException("Connection closed during file data receive.");
            md5.TransformBlock(buffer, 0, read, null, 0);
            destination.Write(buffer, 0, read);
            remaining -= read;
        }
    }
}
