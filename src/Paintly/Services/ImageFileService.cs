using Paintly.Drawing;
using SkiaSharp;
namespace Paintly.Services;
public sealed class ImageFileService
{
    public RasterDocument Open(string path)
    {
        using var stream = File.OpenRead(path);
        using var codec = SKCodec.Create(stream) ?? throw new InvalidDataException(Localizer.T("Nie można rozpoznać formatu obrazu."));
        RasterDocument.ValidateSize(codec.Info.Width, codec.Info.Height);
        var bitmap = new SKBitmap(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        try
        {
            if (bitmap.GetPixels() == IntPtr.Zero) throw new OutOfMemoryException();
            if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
                throw new InvalidDataException(Localizer.T("Obraz jest uszkodzony lub niekompletny."));
        }
        catch { bitmap.Dispose(); throw; }
        return new RasterDocument(bitmap);
    }
    public void SavePng(RasterDocument document,string path)
    {
        if(!Path.GetExtension(path).Equals(".png",StringComparison.OrdinalIgnoreCase)) throw new ArgumentException(Localizer.T("Wymagane rozszerzenie .png."));
        Save(document,path);
    }
    public void Save(RasterDocument document,string path)
    {
        string extension=Path.GetExtension(path).ToLowerInvariant();
        if(extension is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp")) throw new ArgumentException(Localizer.T("Obsługiwane formaty: PNG, JPG, BMP i WebP."));
        using var snapshot=document.CompositeSnapshot();
        SKBitmap? flattened=null;
        try
        {
            var bitmap=snapshot;
            if(extension is ".jpg" or ".jpeg" or ".bmp")
            {
                flattened=new SKBitmap(snapshot.Width,snapshot.Height,SKColorType.Bgra8888,SKAlphaType.Premul);
                using var canvas=new SKCanvas(flattened); canvas.Clear(SKColors.White); canvas.DrawBitmap(snapshot,0,0); bitmap=flattened;
            }
            var temp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $".paintly-{Guid.NewGuid():N}.tmp");
            try
            {
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    if(extension==".bmp") WriteBmp(bitmap,output);
                    else
                    {
                        using var image=SKImage.FromBitmap(bitmap);
                        var format=extension==".webp"?SKEncodedImageFormat.Webp:extension==".png"?SKEncodedImageFormat.Png:SKEncodedImageFormat.Jpeg;
                        using var data=image.Encode(format,extension==".webp"?100:95)??throw new IOException(Localizer.T("Kodek eksportu jest niedostępny."));
                        data.SaveTo(output);
                    }
                    output.Flush(true);
                }
                File.Move(temp,path,true);
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }
        finally { flattened?.Dispose(); }
    }
    private static void WriteBmp(SKBitmap bitmap,Stream output)
    {
        using var writer=new BinaryWriter(output,System.Text.Encoding.UTF8,true);
        int stride=(bitmap.Width*3+3)&~3, bytes=stride*bitmap.Height;
        writer.Write((ushort)0x4D42); writer.Write(54+bytes); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(bitmap.Width); writer.Write(bitmap.Height); writer.Write((ushort)1); writer.Write((ushort)24);
        writer.Write(0); writer.Write(bytes); writer.Write(2835); writer.Write(2835); writer.Write(0); writer.Write(0);
        var row=new byte[stride];
        var pixels=bitmap.GetPixelSpan();
        for(int y=bitmap.Height-1;y>=0;y--)
        {
            int start=y*bitmap.RowBytes;
            for(int x=0;x<bitmap.Width;x++) { row[x*3]=pixels[start+x*4]; row[x*3+1]=pixels[start+x*4+1]; row[x*3+2]=pixels[start+x*4+2]; }
            writer.Write(row);
        }
    }
}
