using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace GlobalTechDDI.Api.Services;

/// <summary>
/// Common service for export file operations: gzip compression, MD5 checksums, .flag metadata files.
/// </summary>
public class ExportFileService
{
    /// <summary>
    /// Compress content using gzip and return the compressed bytes.
    /// </summary>
    public byte[] CompressGzip(string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal))
        {
            gzip.Write(bytes, 0, bytes.Length);
        }
        return output.ToArray();
    }

    /// <summary>
    /// Compute MD5 hash of content string. Returns lowercase hex string.
    /// </summary>
    public string ComputeMd5(string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var hash = MD5.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Compute MD5 hash of byte array. Returns lowercase hex string.
    /// </summary>
    public string ComputeMd5(byte[] data)
    {
        var hash = MD5.HashData(data);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Generate .flag file content with export metadata.
    /// Format matches original GlobalTech:
    ///   timestamp=&lt;ISO8601&gt;
    ///   filename=&lt;name&gt;
    ///   md5=&lt;hash&gt;
    ///   num_of_lines=&lt;count&gt;
    /// </summary>
    public string GenerateFlag(string filename, string content, string? md5 = null)
    {
        var lineCount = content.Split('\n').Length;
        var hash = md5 ?? ComputeMd5(content);

        var sb = new StringBuilder();
        sb.AppendLine($"timestamp={DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}");
        sb.AppendLine($"filename={filename}");
        sb.AppendLine($"md5={hash}");
        sb.AppendLine($"num_of_lines={lineCount}");
        return sb.ToString();
    }

    /// <summary>
    /// Write export files to disk: the content file (optionally gzipped), .md5, and .flag.
    /// </summary>
    public async Task WriteExportToDiskAsync(string outputDir, string filename, string content, bool gzip = true)
    {
        Directory.CreateDirectory(outputDir);

        var md5Content = ComputeMd5(content);

        if (gzip)
        {
            var compressed = CompressGzip(content);
            var gzFilename = filename + ".gz";
            var gzPath = Path.Combine(outputDir, gzFilename);

            await File.WriteAllBytesAsync(gzPath, compressed);

            // .md5 for gzipped file
            var md5Gz = ComputeMd5(compressed);
            await File.WriteAllTextAsync(Path.Combine(outputDir, gzFilename + ".md5"), md5Gz);

            // .flag references the gz file
            var flag = GenerateFlag(gzFilename, content, md5Content);
            var flagPath = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(filename) + ".flag");
            await File.WriteAllTextAsync(flagPath, flag);
        }
        else
        {
            var filePath = Path.Combine(outputDir, filename);
            await File.WriteAllTextAsync(filePath, content);

            // .md5
            await File.WriteAllTextAsync(filePath + ".md5", md5Content);

            // .flag
            var flag = GenerateFlag(filename, content, md5Content);
            var flagPath = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(filename) + ".flag");
            await File.WriteAllTextAsync(flagPath, flag);
        }
    }
}
