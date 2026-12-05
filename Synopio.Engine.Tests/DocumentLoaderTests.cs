using System.Globalization;
using System.IO.Compression;
using System.Text;
using Synopio.Engine.Documents;
using UglyToad.PdfPig.Exceptions;

namespace Synopio.Engine.Tests;

public sealed class DocumentLoaderTests : IDisposable
{
    // Fields
    private readonly string _directory = Directory.CreateTempSubdirectory("synopio-tests-").FullName;

    // Helpers
    private string WriteFile(string fileName, byte[] content)
    {
        var path = Path.Combine(_directory, fileName);
        File.WriteAllBytes(path, content);
        return path;
    }

    private static byte[] CreateDocx(string documentXml)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(archive.CreateEntry("word/document.xml").Open(), Encoding.UTF8);
            writer.Write(documentXml);
        }

        return stream.ToArray();
    }

    private static byte[] CreateEncryptedPdf()
    {
        // The /O and /U values match no password, so the empty user password is rejected.
        var hash = new string('A', 64);
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 200] >>",
            $"<< /Filter /Standard /V 1 /R 2 /O <{hash}> /U <{hash}> /P -4 >>",
        };

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var index = 0; index < objects.Length; index++)
        {
            offsets.Add(pdf.Length);
            pdf.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }

        var xref = pdf.Length;
        pdf.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            pdf.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        }

        var id = new string('0', 32);
        pdf.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R /Encrypt 4 0 R /ID [<{id}> <{id}>] >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    public static TheoryData<string, byte[]> BrokenDocuments() => new()
    {
        { "encrypted.pdf", CreateEncryptedPdf() },
        { "not-a-pdf.pdf", Encoding.ASCII.GetBytes("This is not a PDF file.") },
        { "truncated.pdf", Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<< /Type /Catalog") },
        { "not-a-zip.docx", Encoding.ASCII.GetBytes("This is not a Word document.") },
        { "malformed-xml.docx", CreateDocx("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p>") },
        { "with-dtd.docx", CreateDocx("<!DOCTYPE w:document [<!ENTITY x \"x\">]><w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"/>") },
        { "without-document.docx", CreateDocxWithoutDocument() },
    };

    private static byte[] CreateDocxWithoutDocument()
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            archive.CreateEntry("word/styles.xml");
        }

        return stream.ToArray();
    }

    // Tests
    [Theory]
    [MemberData(nameof(BrokenDocuments))]
    public void BrokenDocumentThrowsDocumentReadException(string fileName, byte[] content)
    {
        var path = WriteFile(fileName, content);

        var exception = Assert.Throws<DocumentReadException>(() => DocumentLoader.Load(path));

        Assert.NotNull(exception.InnerException);
        Assert.False(string.IsNullOrWhiteSpace(exception.Message));
    }

    [Fact]
    public void EncryptedPdfKeepsTheReaderExceptionAsInnerException()
    {
        var path = WriteFile("encrypted.pdf", CreateEncryptedPdf());

        var exception = Assert.Throws<DocumentReadException>(() => DocumentLoader.Load(path));

        Assert.IsType<PdfDocumentEncryptedException>(exception.InnerException);
    }

    [Fact]
    public void MissingFileThrowsIOException()
    {
        Assert.ThrowsAny<IOException>(() => DocumentLoader.Load(Path.Combine(_directory, "missing.pdf")));
    }

    [Fact]
    public void UnsupportedExtensionThrowsNotSupportedException()
    {
        var path = WriteFile("document.xyz", [1, 2, 3]);

        Assert.Throws<NotSupportedException>(() => DocumentLoader.Load(path));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
