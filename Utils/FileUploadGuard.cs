using Microsoft.AspNetCore.Http;

namespace C300.Utils;

public class FileUploadGuard
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".csv", ".txt", ".zip"
    };

    private static readonly Dictionary<string, byte[]> Signatures = new()
    {
        [".pdf"] = new byte[] { 0x25, 0x50, 0x44, 0x46 }, // %PDF
        [".jpg"] = new byte[] { 0xFF, 0xD8, 0xFF },
        [".jpeg"] = new byte[] { 0xFF, 0xD8, 0xFF },
        [".png"] = new byte[] { 0x89, 0x50, 0x4E, 0x47 }
    };

    public static bool IsAllowedExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return AllowedExtensions.Contains(extension);
    }

    public static bool HasValidSignature(string fileName, Stream stream)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!Signatures.TryGetValue(extension, out var signature)) return true;

        var header = new byte[signature.Length];
        var read = stream.Read(header, 0, header.Length);
        return read >= signature.Length && header.Take(read).SequenceEqual(signature);
    }

    public bool IsAllowed(IFormFile file, out string reason)
    {
        if (file is null || file.Length == 0)
        {
            reason = "The file is empty.";
            return false;
        }

        if (file.Length > 10 * 1024 * 1024)
        {
            reason = "Attachments must be 10 MB or smaller.";
            return false;
        }

        if (!IsAllowedExtension(file.FileName))
        {
            reason = "That file type is not allowed.";
            return false;
        }

        if (!HasValidSignature(file.FileName, file.OpenReadStream()))
        {
            reason = "The file content does not match its extension.";
            return false;
        }

        reason = string.Empty;
        return true;
    }
}
