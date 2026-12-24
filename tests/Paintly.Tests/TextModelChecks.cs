using Paintly.Drawing;
using Paintly.Services;
using SkiaSharp;

static class TextModelChecks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    static TextObject Sample(string text = "Hello wonderful world", float x = 20, float y = 20) => new()
    {
        Text = text, X = x, Y = y, Width = 120, Height = 40, FontFamily = "Segoe UI", FontSize = 24,
        Color = SKColors.Black, Opacity = 255,
    };
    static bool HasInkInside(SKBitmap bitmap, SKRect bounds)
    {
        int left = Math.Max(0, (int)MathF.Floor(bounds.Left)), top = Math.Max(0, (int)MathF.Floor(bounds.Top));
        int right = Math.Min(bitmap.Width, (int)MathF.Ceiling(bounds.Right)), bottom = Math.Min(bitmap.Height, (int)MathF.Ceiling(bounds.Bottom));
        for (int y = top; y < bottom; y++) for (int x = left; x < right; x++)
        {
            var c = bitmap.GetPixel(x, y);
            if (c.Red < 180 || c.Green < 180 || c.Blue < 180) return true;
        }
        return false;
    }

    public static void Run(string temp)
    {
        var sample = Sample();
        Check(TextBoxLayout.Lines(sample).Count >= 2 && TextBoxLayout.AutoHeight(sample) > sample.FontSize,
            "long text wraps to the field width and grows its height");
        var wide = Sample(); wide.Width = 420;
        Check(TextBoxLayout.Lines(wide).Count == 1 && TextBoxLayout.AutoHeight(wide) < TextBoxLayout.AutoHeight(sample),
            "wider field needs fewer lines and has smaller automatic height");

        using (var d = new RasterDocument(400, 300, SKColors.White))
        {
            var id = d.AddText(Sample());
            Check(d.TextCount == 1 && d.Revision == 1 && d.CanUndo, "adding text records one undo step");
            var bounds = TextBoxLayout.Bounds(d.GetText(id)!);
            using (var raw = d.Snapshot()) Check(!HasInkInside(raw, bounds), "raw raster stays unchanged under an editable text field");
            using (var composite = d.CompositeSnapshot()) Check(HasInkInside(composite, bounds), "composite snapshot paints the text above the raster");

            var baseline = d.CaptureTexts(); long revision = d.Revision;
            d.UpdateTextLive(id, t => t.Text = "Zmieniony tekst");
            Check(d.Revision == revision && d.GetText(id)!.Text == "Zmieniony tekst", "live typing changes the text without bumping history");
            Check(d.CommitTextChange(baseline, revision) && d.Revision > revision, "committing typing creates one history step");
            Check(d.Undo() && d.Revision == revision && d.GetText(id)!.Text == "Hello wonderful world", "undo reverts the whole typing step");
            Check(d.Redo() && d.GetText(id)!.Text == "Zmieniony tekst", "redo restores committed typing");

            baseline = d.CaptureTexts(); revision = d.Revision;
            d.RemoveTextLive(id);
            Check(d.CommitTextChange(baseline, revision) && d.TextCount == 0, "removing a text field is undoable");
            Check(d.Undo() && d.TextCount == 1 && d.GetText(id)!.Text == "Zmieniony tekst", "undo brings the removed field back");

            baseline = d.CaptureTexts(); revision = d.Revision;
            d.UpdateTextLive(id, t => { t.X = 70; t.Width = 90; });
            Check(d.CommitTextChange(baseline, revision) && d.GetText(id)!.X == 70, "moving or resizing commits independently");
            Check(d.Undo() && d.GetText(id)!.X == 20, "undo restores field geometry");

            d.Begin(new SKPoint(5, 5), 4, SKColors.Red, 255); d.Commit();
            Check(d.TextCount == 1 && d.Sample(5, 5).Red > 200, "raster edits keep editable text boxes");
            d.Undo(); Check(d.TextCount == 1 && d.Sample(5, 5) == SKColors.White, "undoing a raster edit keeps text boxes");

            baseline = d.CaptureTexts(); d.AddTextLive(Sample("Kopia", 200, 120));
            d.RestoreTextsLive(baseline);
            Check(!d.CommitTextChange(baseline, d.Revision) && d.TextCount == 1, "cancelled live text changes leave no history");
            Check(TextBoxLayout.Bounds(Sample()).Width == 120, "field bounds follow the document size");
        }

        using (var d = new RasterDocument(200, 100, SKColors.White))
        {
            var id = d.AddText(Sample("Obrót", 10, 10)); long revision = d.Revision;
            var bounds = TextBoxLayout.Bounds(d.GetText(id)!);
            d.Transform(ImageTransform.RotateRight);
            Check(d.Width == 100 && d.Height == 200 && d.TextCount == 0, "rotation bakes text boxes into the bitmap");
            using (var rotated = d.Snapshot()) Check(rotated.Bytes.Any(v => v < 240), "baked rotation keeps text pixels");
            Check(d.Undo() && d.Width == 200 && d.Height == 100 && d.TextCount == 1 && d.Revision == revision && d.GetText(id)!.Text == "Obrót",
                "undoing rotation restores the editable text box");
            d.Redo(); Check(d.Width == 100 && d.TextCount == 0, "redo bakes the text again");
        }
        using (var d = new RasterDocument(200, 100, SKColors.White))
        {
            var id = d.AddText(Sample("Kadr", 10, 10));
            d.Crop(SelectionRegion.Rectangle(new(0, 0), new(150, 100)));
            Check(d.Width == 150 && d.TextCount == 0 && d.GetText(id) is null, "crop bakes text boxes into the cropped image");
            d.Undo(); Check(d.Width == 200 && d.TextCount == 1 && d.GetText(id) is not null, "undoing crop restores editable text");
        }
        using (var d = new RasterDocument(200, 100, SKColors.White))
        {
            var id = d.AddText(Sample("Skala", 10, 10));
            d.Resize(100, 50);
            Check(d.Width == 100 && d.Height == 50 && d.TextCount == 0, "resize bakes text boxes into the resampled image");
            d.Undo(); Check(d.Width == 200 && d.TextCount == 1 && d.GetText(id) is not null, "undoing resize restores editable text");
        }
        using (var d = new RasterDocument(200, 100, SKColors.White))
        {
            for (int i = 0; i < 24; i++)
            {
                var before = d.CaptureTexts(); long rev = d.Revision;
                d.AddTextLive(Sample("Linia " + i, 5, 5 + i));
                Check(d.CommitTextChange(before, rev), "text history step " + i);
            }
            Check(d.HistoryBytes == 0 && d.TextCount == 24, "text-only history does not duplicate raster snapshots");
            int undone = 0; while (d.Undo()) undone++;
            Check(undone == 24 && d.TextCount == 0, "all text-only steps undo cleanly");
            int redone = 0; while (d.Redo()) redone++;
            Check(redone == 24 && d.TextCount == 24, "all text-only steps redo cleanly");
        }

        using (var d = new RasterDocument(24, 24, SKColors.White))
        {
            var id = d.AddText(Sample("A", 2, 2));
            d.Begin(new SKPoint(4, 4), 4, SKColors.Red, 255); d.Commit();
            Check(d.Undo() && d.Sample(4, 4) == SKColors.White && d.TextCount == 1, "undo raster edit after text keeps text and old raster");
            Check(d.Undo() && d.TextCount == 0 && d.Sample(4, 4) == SKColors.White, "then undo text insertion on the older raster");
            Check(d.Redo() && d.TextCount == 1 && d.Sample(4, 4) == SKColors.White, "redo text insertion without duplicating the raster ownership");
            Check(d.Redo() && d.Sample(4, 4).Red > 200 && d.TextCount == 1, "redo raster edit after text history");
            Check(d.Undo() && d.Sample(4, 4) == SKColors.White, "undo raster edit again before a text branch");
            var before = d.CaptureTexts(); long rev = d.Revision;
            d.UpdateTextLive(id, t => t.Text = "Nowa gałąź");
            Check(d.CommitTextChange(before, rev), "new text edit clears redo states safely");
            d.Begin(new SKPoint(8, 8), 4, SKColors.Blue, 255); d.Commit();
            Check(d.Undo() && d.Sample(8, 8) == SKColors.White && d.GetText(id)!.Text == "Nowa gałąź",
                "mixed raster/text history remains stable after redo disposal");
            Check(d.Undo() && d.GetText(id)!.Text == "A" && d.TextCount == 1, "undo returns to the text state before the branch");
        }

        var service = new ImageFileService();
        using (var d = new RasterDocument(240, 120, SKColors.White))
        {
            d.AddText(Sample("Zapis", 10, 10));
            string path = Path.Combine(temp, "text-export.png");
            service.Save(d, path);
            using var opened = service.Open(path);
            using var pixels = opened.Snapshot();
            Check(opened.TextCount == 0 && pixels.Bytes.Any(v => v < 220), "PNG export bakes editable text into the saved image");
        }
    }
}
