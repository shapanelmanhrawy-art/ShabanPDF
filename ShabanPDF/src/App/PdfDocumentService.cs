using System.Drawing;
using System.IO;
using System.Windows.Media.Imaging;
using PDFtoImage;
using SkiaSharp;
namespace Shaban.App;

/// <summary>Rendering only. It never writes to the source file and knows nothing about annotations.</summary>
public sealed class PdfDocumentService
{
    private static readonly SemaphoreSlim Gate = new(1, 1); // PDFium is not thread safe
    private readonly byte[] _bytes;
    public IReadOnlyList<SizeF> PageSizes { get; }
    public int PageCount => PageSizes.Count;

    private PdfDocumentService(byte[] bytes, IReadOnlyList<SizeF> sizes) { _bytes = bytes; PageSizes = sizes; }

    public static async Task<PdfDocumentService> OpenAsync(string path)
    {
        var bytes = await File.ReadAllBytesAsync(path);
        await Gate.WaitAsync();
        try { return new(bytes, await Task.Run(() => Conversion.GetPageSizes(bytes).ToList())); }
        finally { Gate.Release(); }
    }

    public async Task<BitmapSource> RenderAsync(int page, int dpi)
    {
        await Gate.WaitAsync();
        try
        {
            return await Task.Run<BitmapSource>(() =>
            {
                using var bitmap = Conversion.ToImage(_bytes, page: page,
                    options: new RenderOptions(Dpi: dpi, WithAnnotations: true, WithFormFill: true));
                using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
                using var stream = new MemoryStream(data.ToArray());
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            });
        }
        finally { Gate.Release(); }
    }
}
