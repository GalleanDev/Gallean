namespace Gallean.Assets;

public interface IAssetDecoder<TPixels>
{
    AssetSprite<TPixels> DecodeFrame(AssetKey key, AssetSpriteMetadata metadata, ReadOnlyMemory<byte> data);

    AssetSpriteLayer<TPixels> DecodeLayer(AssetSpriteMetadata frame, int pixelWidth, int pixelHeight, ReadOnlyMemory<byte> data);

    AssetColorTable<TPixels> DecodeColorTable(int size, ReadOnlyMemory<byte> data);
}
