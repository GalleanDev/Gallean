using System.IO.Compression;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class UpdateInstallerTests
{
    [Test]
    public void InstallTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("game/Common");
        sb.WriteTextFile("game/Gallean", "client 1");
        sb.WriteTextFile("game/Common/GAI.json", "ai 1");
        sb.WriteTextFile("game/Common/Gone.json", "gone 1");
        sb.WriteTextFile("game/base.galleanpack", "pack");
        sb.WriteTextFile("game/Renegades.galleandata", "mod");
        sb.CreateDirectory("game/Mods");
        sb.WriteTextFile("game/Mods/Alliance.galleandata", "mod");

        sb.CreateDirectory("package/Gallean-2-test/Common");
        sb.WriteTextFile("package/Gallean-2-test/Gallean", "client 2");
        sb.WriteTextFile("package/Gallean-2-test/Common/GAI.json", "ai 2");
        ZipFile.CreateFromDirectory(sb.GetPath("package"), sb.GetPath("Gallean-2-test.zip"));

        UpdateInstaller installer = new(sb.GetPath("game"));
        installer.Install(sb.GetPath("Gallean-2-test.zip"));
        installer.Cleanup();

        Assert.That(sb.GetTree(), Is.EquivalentTo(
        [
            "Gallean-2-test.zip",
            "game/",
            "game/Gallean",
            "game/Common/",
            "game/Common/GAI.json",
            "game/base.galleanpack",
            "game/Renegades.galleandata",
            "game/Mods/",
            "game/Mods/Alliance.galleandata",
            "package/",
            "package/Gallean-2-test/",
            "package/Gallean-2-test/Gallean",
            "package/Gallean-2-test/Common/",
            "package/Gallean-2-test/Common/GAI.json"
        ]));
        Assert.That(sb.ReadTextFile("game/Gallean"), Is.EqualTo("client 2"));
        Assert.That(sb.ReadTextFile("game/Common/GAI.json"), Is.EqualTo("ai 2"));
        Assert.That(sb.ReadTextFile("game/base.galleanpack"), Is.EqualTo("pack"));
    }

    [Test]
    public void InstallInterruptTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("game/.tmp/pending/Common");
        sb.CreateDirectory("game/.tmp/previous/Common");
        sb.WriteTextFile("game/Gallean", "client 2");
        sb.WriteTextFile("game/libSkiaSharp.so", "skia 1");
        sb.WriteTextFile("game/.tmp/pending/libSkiaSharp.so", "skia 2");
        sb.WriteTextFile("game/.tmp/pending/Common/GAI.json", "ai 2");
        sb.WriteTextFile("game/.tmp/previous/Gallean", "client 1");
        sb.WriteTextFile("game/.tmp/previous/Common/GAI.json", "ai 1");

        UpdateInstaller installer = new(sb.GetPath("game"));
        installer.Cleanup();

        Assert.That(sb.GetTree(), Is.EquivalentTo(
        [
            "game/",
            "game/Gallean",
            "game/Common/",
            "game/Common/GAI.json",
            "game/libSkiaSharp.so"
        ]));
        Assert.That(sb.ReadTextFile("game/Gallean"), Is.EqualTo("client 2"));
        Assert.That(sb.ReadTextFile("game/Common/GAI.json"), Is.EqualTo("ai 2"));
        Assert.That(sb.ReadTextFile("game/libSkiaSharp.so"), Is.EqualTo("skia 2"));
    }
}
