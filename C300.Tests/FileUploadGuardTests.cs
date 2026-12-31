using C300.Utils;

namespace C300.Tests;

public class FileUploadGuardTests
{
    [Fact]
    public void IsAllowedExtension_AcceptsDocumentsAndImages()
    {
        Assert.True(FileUploadGuard.IsAllowedExtension("report.pdf"));
        Assert.True(FileUploadGuard.IsAllowedExtension("photo.jpg"));
        Assert.True(FileUploadGuard.IsAllowedExtension("data.CSV"));
    }

    [Fact]
    public void IsAllowedExtension_RejectsExecutables()
    {
        Assert.False(FileUploadGuard.IsAllowedExtension("payload.exe"));
        Assert.False(FileUploadGuard.IsAllowedExtension("script.ps1"));
    }

    [Fact]
    public void HasValidSignature_ChecksPdfHeader()
    {
        using var stream = new MemoryStream("%PDF-1.4 test"u8.ToArray());
        Assert.True(FileUploadGuard.HasValidSignature("report.pdf", stream));

        using var fake = new MemoryStream(new byte[] { 0x00, 0x01, 0x02, 0x03 });
        Assert.False(FileUploadGuard.HasValidSignature("fake.pdf", fake));
    }

    [Fact]
    public void HasValidSignature_IgnoresTypesWithoutSignatures()
    {
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
        Assert.True(FileUploadGuard.HasValidSignature("data.csv", stream));
    }
}
