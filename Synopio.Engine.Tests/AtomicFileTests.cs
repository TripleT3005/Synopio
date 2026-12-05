using Synopio.Engine.IO;

namespace Synopio.Engine.Tests;

public sealed class AtomicFileTests : IDisposable
{
    // Fields
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"synopio-atomic-{Guid.NewGuid():N}");

    // Constructor
    public AtomicFileTests() => Directory.CreateDirectory(_directory);

    // Tests
    [Fact]
    public void WritesAndReplacesTheFileWithoutLeftovers()
    {
        var path = Path.Combine(_directory, "export.docx");

        AtomicFile.WriteAllText(path, "erste Fassung");
        AtomicFile.WriteAllText(path, "zweite Fassung");

        Assert.Equal("zweite Fassung", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(_directory));
    }

    [Fact]
    public void AFailedWriteKeepsThePreviousFile()
    {
        var path = Path.Combine(_directory, "projekt.synopio");
        AtomicFile.WriteAllText(path, "gespeichert");

        var failure = Assert.Throws<InvalidOperationException>(() => AtomicFile.Write(path, stream =>
        {
            stream.WriteByte(1);
            throw new InvalidOperationException("Abbruch");
        }));

        Assert.Equal("Abbruch", failure.Message);
        Assert.Equal("gespeichert", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(_directory));
    }

    // Cleanup
    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
