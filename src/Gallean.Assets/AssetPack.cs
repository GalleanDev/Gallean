using System.Buffers.Binary;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace Gallean.Assets;

public sealed partial class AssetPack : IDisposable
{
    public const int CurrentFormat = 27;
    private const int HeaderLength = 32;
    private const int MaxManifestLength = 256 * 1024 * 1024;

    private static readonly byte[] Magic = "GALLEANPACK"u8.ToArray();

    private readonly AbstractBlobReader reader;

    private AssetPack(AbstractBlobReader reader, AssetManifest manifest)
    {
        this.reader = reader;

        Manifest = manifest;
    }

    public AssetManifest Manifest { get; }

    public void Dispose()
    {
        reader.Dispose();
    }

    public ReadOnlyMemory<byte> ReadSprite(AssetManifestSprite sprite)
    {
        return ReadBlob(sprite.Offset, sprite.Length);
    }

    public ReadOnlyMemory<byte> ReadAnimationFrame(AssetManifestAnimationFrame frame)
    {
        return ReadBlob(frame.Offset, frame.Length);
    }

    public ReadOnlyMemory<byte> ReadSpriteLayer(AssetManifestSpriteLayer layer)
    {
        return ReadBlob(layer.Offset, layer.Length);
    }

    public ReadOnlyMemory<byte> ReadColorTable(AssetManifestColorTable colorTable)
    {
        return ReadBlob(colorTable.Offset, colorTable.Length);
    }

    public AssetStream OpenSprite(AssetManifestSprite sprite)
    {
        return OpenBlob(sprite.Offset, sprite.Length);
    }

    public AssetStream OpenSound(AssetManifestSound sound)
    {
        return OpenBlob(sound.Offset, sound.Length);
    }

    private ReadOnlyMemory<byte> ReadBlob(long offset, int length)
    {
        byte[] buffer = new byte[length];

        ReadExactly(reader, buffer, HeaderLength + offset);

        return buffer;
    }

    private AssetStream OpenBlob(long offset, int length)
    {
        return new AssetStream(() => new BlobStream(reader, HeaderLength + offset, length));
    }

    private static void ReadExactly(AbstractBlobReader reader, Span<byte> buffer, long offset)
    {
        int read = 0;

        while (read < buffer.Length)
        {
            int current = reader.Read(buffer[read..], offset + read);

            if (current <= 0)
            {
                throw new EndOfStreamException();
            }

            read += current;
        }
    }

    public static AssetPack Read(string path)
    {
        SafeFileHandle handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.RandomAccess);

        return Read(new BlobFileReader(handle));
    }

    public static AssetPack Read(Stream stream)
    {
        return Read(new BlobStreamReader(stream));
    }

    private static AssetPack Read(AbstractBlobReader reader)
    {
        try
        {
            long length = reader.Length;

            if (length < HeaderLength)
            {
                throw new InvalidDataException("The data is not a valid Gallean asset pack.");
            }

            byte[] header = new byte[HeaderLength];

            ReadExactly(reader, header, 0);

            if (!header.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            {
                throw new InvalidDataException("The data is not a valid Gallean asset pack.");
            }

            int format = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(12));

            if (format != CurrentFormat)
            {
                throw new AssetPackUnsupportedFormatException($"Unsupported asset pack format '{format}'.");
            }

            long manifestOffset = BinaryPrimitives.ReadInt64LittleEndian(header.AsSpan(16));
            long manifestLength = BinaryPrimitives.ReadInt64LittleEndian(header.AsSpan(24));

            if (manifestOffset < HeaderLength || manifestOffset > length)
            {
                throw new InvalidDataException($"The asset pack manifest offset '{manifestOffset}' is out of range.");
            }

            if (manifestLength < 0 || manifestLength > MaxManifestLength || manifestOffset > length - manifestLength)
            {
                throw new InvalidDataException($"The asset pack manifest length '{manifestLength}' is out of range.");
            }

            byte[] manifestBytes = new byte[manifestLength];

            ReadExactly(reader, manifestBytes, manifestOffset);

            AssetManifest? manifest = JsonSerializer.Deserialize(manifestBytes, AssetPackJsonContext.Default.AssetManifest);

            if (manifest is null)
            {
                throw new InvalidDataException("The asset pack manifest is empty.");
            }

            return new AssetPack(reader, manifest);
        }
        catch
        {
            reader.Dispose();
            throw;
        }
    }
}
