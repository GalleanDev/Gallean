namespace Gallean.Assets;

public sealed partial class AssetPack
{
    public sealed partial class Writer
    {
        public sealed record EncodedColorTable(int Size, ReadOnlyMemory<byte> Data);
    }
}
