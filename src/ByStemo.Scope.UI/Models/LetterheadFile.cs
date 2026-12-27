using System.IO;
using ByStemo.Scope.Core.Models;
using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

namespace ByStemo.Scope.UI.Models;

/// <summary>Reads a letterhead: a picture as it is, or the first page of a PDF made into one.</summary>
public static class LetterheadFile
{
    public const string Filter = "Carta intestata|*.pdf;*.png;*.jpg;*.jpeg;*.svg";

    public static async Task<byte[]> ReadAsync(string file)
    {
        byte[] picture;
        try { picture = file.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? await FirstPageAsync(file) : await File.ReadAllBytesAsync(file); }
        catch (Exception ex) { throw new ModelException("Non è stato possibile leggere il file. Se è un PDF, controlla che non sia protetto da password.", ex); }
        return DocumentModel.PictureProblem(picture) is { } problem ? throw new ModelException(problem) : picture;
    }

    private static async Task<byte[]> FirstPageAsync(string file)
    {
        var pdf = await PdfDocument.LoadFromFileAsync(await StorageFile.GetFileFromPathAsync(Path.GetFullPath(file)));
        using var page = pdf.GetPage(0);
        using var stream = new InMemoryRandomAccessStream();
        // An A4 sheet at 200 dots per inch.
        await page.RenderToStreamAsync(stream, new PdfPageRenderOptions { DestinationWidth = 1654 });
        using var reader = new DataReader(stream.GetInputStreamAt(0));
        await reader.LoadAsync((uint)stream.Size);
        var bytes = new byte[stream.Size];
        reader.ReadBytes(bytes);
        return bytes;
    }
}
