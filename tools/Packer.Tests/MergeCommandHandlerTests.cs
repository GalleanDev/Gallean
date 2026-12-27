using System.Buffers.Binary;
using Gallean.Tests.Common;

namespace Packer.Tests;

public sealed class MergeCommandHandlerTests
{
    private static void WritePack(string path, bool sparse, string id, byte[] data)
    {
        AssetSpriteMetadata metadata = new(2, 2, 2, 2, 0, 0, Additive: false);
        AssetPack.Writer.EncodedFrame frame = new(metadata, new AssetPack.Writer.EncodedImage(2, 2, data), []);

        using AssetPack.Writer writer = AssetPack.Writer.Create(path, sparse, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "0.1.0+2d40300");

        writer.AddSprite(id, frame, [], colorTable: null);
        writer.Complete();
    }

    [Test]
    public void MergeTest()
    {
        using Sandbox sb = Sandbox.Create();

        string firstPath = sb.GetPath("first.galleanpack");
        string secondPath = sb.GetPath("second.galleanpack");
        string outputPath = sb.GetPath("merged.galleanpack");

        WritePack(firstPath, sparse: true, "unit-face/g000uu7561#mns", [1]);
        WritePack(secondPath, sparse: true, "unit-face/g000uu7562#mns", [2]);

        StringWriter output = new() { NewLine = "\n" };
        StringWriter error = new() { NewLine = "\n" };
        MergeCommandHandler handler = new(new PackerOutput(output, error));

        int exitCode = handler.Run(new MergeCommandOptions(firstPath, secondPath, outputPath));

        Assert.That(exitCode, Is.EqualTo(0));
        Assert.That(output.ToString(), Is.EqualTo($"  2/2 keys processed...\nMerged 2 entries, dropped 0 overridden entries: {outputPath}.\n"));
        Assert.That(error.ToString(), Is.EqualTo(string.Empty));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["first.galleanpack", "second.galleanpack", "merged.galleanpack"]));
    }

    [Test]
    public void MissingPackTest()
    {
        using Sandbox sb = Sandbox.Create();

        string firstPath = sb.GetPath("first.galleanpack");
        string secondPath = sb.GetPath("second.galleanpack");

        WritePack(firstPath, sparse: true, "unit-face/g000uu7561#mns", [1]);

        StringWriter output = new() { NewLine = "\n" };
        StringWriter error = new() { NewLine = "\n" };
        MergeCommandHandler handler = new(new PackerOutput(output, error));

        int exitCode = handler.Run(new MergeCommandOptions(firstPath, secondPath, sb.GetPath("merged.galleanpack")));

        Assert.That(exitCode, Is.EqualTo(1));
        Assert.That(output.ToString(), Is.EqualTo(string.Empty));
        Assert.That(error.ToString(), Is.EqualTo($"Asset pack '{secondPath}' was not found.\n"));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["first.galleanpack"]));
    }

    [Test]
    public void OutputIsInputTest()
    {
        using Sandbox sb = Sandbox.Create();

        string firstPath = sb.GetPath("first.galleanpack");
        string secondPath = sb.GetPath("second.galleanpack");
        string outputPath = sb.GetPath("missing/../second.galleanpack");

        WritePack(firstPath, sparse: true, "unit-face/g000uu7561#mns", [1]);
        WritePack(secondPath, sparse: true, "unit-face/g000uu7562#mns", [2]);

        byte[] secondBytes = File.ReadAllBytes(secondPath);

        StringWriter output = new() { NewLine = "\n" };
        StringWriter error = new() { NewLine = "\n" };
        MergeCommandHandler handler = new(new PackerOutput(output, error));

        int exitCode = handler.Run(new MergeCommandOptions(firstPath, secondPath, outputPath));

        Assert.That(exitCode, Is.EqualTo(1));
        Assert.That(output.ToString(), Is.EqualTo(string.Empty));
        Assert.That(error.ToString(), Is.EqualTo($"The output '{outputPath}' is one of the packs to merge.\n"));
        Assert.That(File.ReadAllBytes(secondPath), Is.EqualTo(secondBytes));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["first.galleanpack", "second.galleanpack"]));
    }

    [Test]
    public void NotPackTest()
    {
        using Sandbox sb = Sandbox.Create();

        string firstPath = sb.GetPath("first.galleanpack");
        string secondPath = sb.WriteTextFile("second.galleanpack", "This is a text file and not an asset pack.");

        WritePack(firstPath, sparse: true, "unit-face/g000uu7561#mns", [1]);

        StringWriter output = new() { NewLine = "\n" };
        StringWriter error = new() { NewLine = "\n" };
        MergeCommandHandler handler = new(new PackerOutput(output, error));

        int exitCode = handler.Run(new MergeCommandOptions(firstPath, secondPath, sb.GetPath("merged.galleanpack")));

        Assert.That(exitCode, Is.EqualTo(1));
        Assert.That(output.ToString(), Is.EqualTo(string.Empty));
        Assert.That(error.ToString(), Is.EqualTo($"Asset pack '{secondPath}' could not be read. The data is not a valid Gallean asset pack.\n"));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["first.galleanpack", "second.galleanpack"]));
    }

    [Test]
    public void UnsupportedVersionTest()
    {
        using Sandbox sb = Sandbox.Create();

        string firstPath = sb.GetPath("first.galleanpack");
        string secondPath = sb.GetPath("second.galleanpack");

        WritePack(firstPath, sparse: true, "unit-face/g000uu7561#mns", [1]);
        WritePack(secondPath, sparse: true, "unit-face/g000uu7562#mns", [2]);

        byte[] firstBytes = File.ReadAllBytes(firstPath);
        BinaryPrimitives.WriteInt32LittleEndian(firstBytes.AsSpan(12), 26);
        File.WriteAllBytes(firstPath, firstBytes);

        StringWriter output = new() { NewLine = "\n" };
        StringWriter error = new() { NewLine = "\n" };
        MergeCommandHandler handler = new(new PackerOutput(output, error));

        int exitCode = handler.Run(new MergeCommandOptions(firstPath, secondPath, sb.GetPath("merged.galleanpack")));

        Assert.That(exitCode, Is.EqualTo(1));
        Assert.That(output.ToString(), Is.EqualTo(string.Empty));
        Assert.That(error.ToString(), Is.EqualTo($"Asset pack '{firstPath}' could not be read. Unsupported asset pack format '26'.\n"));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["first.galleanpack", "second.galleanpack"]));
    }

    [Test]
    public void MultipleBasePacksTest()
    {
        using Sandbox sb = Sandbox.Create();

        string firstPath = sb.GetPath("first.galleanpack");
        string secondPath = sb.GetPath("second.galleanpack");

        WritePack(firstPath, sparse: false, "unit-face/g000uu0001", [1]);
        WritePack(secondPath, sparse: false, "unit-face/g000uu0002", [2]);

        StringWriter output = new() { NewLine = "\n" };
        StringWriter error = new() { NewLine = "\n" };
        MergeCommandHandler handler = new(new PackerOutput(output, error));

        int exitCode = handler.Run(new MergeCommandOptions(firstPath, secondPath, sb.GetPath("merged.galleanpack")));

        Assert.That(exitCode, Is.EqualTo(1));
        Assert.That(output.ToString(), Is.EqualTo(string.Empty));
        Assert.That(error.ToString(), Is.EqualTo("Two base packs cannot be merged.\n"));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["first.galleanpack", "second.galleanpack"]));
    }

    [Test]
    public void DamagedPackTest()
    {
        using Sandbox sb = Sandbox.Create();

        string firstPath = sb.GetPath("first.galleanpack");
        string secondPath = sb.GetPath("second.galleanpack");
        string outputPath = sb.WriteTextFile("merged.galleanpack", "An earlier output.");

        WritePack(firstPath, sparse: true, "unit-face/g000uu7561#mns", [1]);
        WritePack(secondPath, sparse: true, "unit-face/g000uu7562#mns", new byte[100]);

        byte[] secondBytes = File.ReadAllBytes(secondPath);
        int lengthIndex = secondBytes.AsSpan().IndexOf("\"Length\":100"u8);
        "\"Length\":999"u8.CopyTo(secondBytes.AsSpan(lengthIndex));
        File.WriteAllBytes(secondPath, secondBytes);

        StringWriter output = new() { NewLine = "\n" };
        StringWriter error = new() { NewLine = "\n" };
        MergeCommandHandler handler = new(new PackerOutput(output, error));

        int exitCode = handler.Run(new MergeCommandOptions(firstPath, secondPath, outputPath));

        Assert.That(exitCode, Is.EqualTo(1));
        Assert.That(output.ToString(), Is.EqualTo(string.Empty));
        Assert.That(error.ToString(), Is.EqualTo("Attempted to read past the end of the stream.\n"));
        Assert.That(sb.ReadTextFile("merged.galleanpack"), Is.EqualTo("An earlier output."));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["first.galleanpack", "second.galleanpack", "merged.galleanpack"]));
    }
}
