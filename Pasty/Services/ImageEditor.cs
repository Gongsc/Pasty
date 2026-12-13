using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Pasty.Services;

internal enum MarkKind { View, Mask, Rectangle, Ellipse }

// 统一用原图像素，右、下边界不包含在选区中。缩放和调整窗口不会改变导出范围。
internal readonly record struct ImageMark(MarkKind Kind, int X, int Y, int Width, int Height, int Stroke);

internal static class ImageEditor
{
    public static Task<byte[]> RenderAsync(string path, ImageMark[] marks) => Task.Run(async () =>
    {
        using var input = File.OpenRead(path).AsRandomAccessStream();
        var decoder = await BitmapDecoder.CreateAsync(input);
        var data = await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight,
            new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);
        var pixels = data.DetachPixelData();
        foreach (var mark in marks)
            Draw(pixels, (int)decoder.PixelWidth, mark);

        // 只编码合成后的像素，不附带原图、缩略图或可移除的标注图层。
        using var output = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight,
            decoder.PixelWidth, decoder.PixelHeight, decoder.DpiX, decoder.DpiY, pixels);
        await encoder.FlushAsync();
        var png = new byte[checked((int)output.Size)];
        using var reader = output.AsStreamForRead();
        reader.Position = 0;
        await reader.ReadExactlyAsync(png);
        return png;
    });

    private static void Draw(byte[] pixels, int stride, ImageMark mark)
    {
        var (kind, left, top, width, height, stroke) = mark;
        var rx = width / 2.0;
        var ry = height / 2.0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (kind == MarkKind.Rectangle && x >= stroke && x < width - stroke &&
                    y >= stroke && y < height - stroke) continue;
                if (kind == MarkKind.Ellipse)
                {
                    var dx = x + 0.5 - rx;
                    var dy = y + 0.5 - ry;
                    if (!Inside(dx, dy, rx, ry) || Inside(dx, dy, rx - stroke, ry - stroke)) continue;
                }

                // 打码必须连同透明像素的 RGB 和 alpha 一起覆盖。
                int offset = ((top + y) * stride + left + x) * 4;
                bool mask = kind == MarkKind.Mask;
                pixels[offset] = mask ? (byte)0 : (byte)55;
                pixels[offset + 1] = mask ? (byte)0 : (byte)48;
                pixels[offset + 2] = mask ? (byte)0 : (byte)235;
                pixels[offset + 3] = 255;
            }
        }

        static bool Inside(double x, double y, double a, double b) =>
            a > 0 && b > 0 && x * x / (a * a) + y * y / (b * b) <= 1;
    }
}
