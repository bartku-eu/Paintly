using Avalonia.Media;
using Paintly.Drawing;
using Paintly.Services;
using Paintly.Tools;
using Paintly.ViewModels;
using SkiaSharp;

static class FeatureChecks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    static SKBitmap Render(RasterDocument d) { var bitmap = new SKBitmap(d.Width, d.Height); using var canvas = new SKCanvas(bitmap); d.Render(canvas, d.Width, d.Height); return bitmap; }
    static ToolContext Context(RasterDocument d, ToolOptions? options = null, SelectionRegion? selection = null, Action<SelectionRegion?>? select = null,
        Action<SKColor>? pick = null, Action<SKColor>? pickSecondary = null) =>
        new(d, options ?? Options(), selection, select ?? (_ => { }), pick ?? (_ => { }), a => a(), () => { }, pickSecondary);
    static ToolOptions Options(int tolerance = 0, bool contiguous = true, bool alphaMove = false, SKColor? key = null) =>
        new(SKColors.Black, 24, 255, ShapeKind.Rectangle, false, tolerance, "", "Segoe UI", 24, false, false, 0, true, float.PositiveInfinity, null, alphaMove, contiguous, key);

    public static void Run()
    {
        // Mask selections with holes, using EvenOdd fill for clipping and rendering.
        int w = 12, h = 12;
        var mask = new bool[w * h];
        for (int y = 2; y < 10; y++) for (int x = 2; x < 10; x++) mask[y * w + x] = true;
        for (int y = 5; y < 7; y++) for (int x = 5; x < 7; x++) mask[y * w + x] = false;
        var ring = SelectionRegion.FromMask(mask, w, h);
        Check(ring.Contains(new SKPoint(3, 3)) && !ring.Contains(new SKPoint(5, 5)) && ring.Contains(new SKPoint(8, 8)),
            "mask selection contains filled pixels and excludes holes");
        using (var doc = new RasterDocument(w, h, SKColors.White))
        {
            doc.ClipRegion = ring;
            doc.Edit(canvas => canvas.Clear(SKColors.Red));
            Check(doc.Sample(3, 3) == SKColors.Red && doc.Sample(5, 5) == SKColors.White && doc.Sample(0, 0) == SKColors.White,
                "mask selection clips drawing and preserves holes");
        }

        // Magic wand: contiguous region, island, tolerance, add/subtract and clipping.
        var noise = new bool[100];
        using (var doc = new RasterDocument(10, 10, SKColors.White))
        {
            doc.Edit(canvas =>
            {
                using var blue = new SKPaint { Color = SKColors.Blue };
                canvas.DrawRect(2, 2, 3, 3, blue);
                canvas.DrawRect(7, 7, 2, 2, blue);
                using var near = new SKPaint { Color = new SKColor(250, 250, 250) };
                canvas.DrawRect(2, 7, 2, 2, near);
            });
            var contiguous = doc.MagicWandMask(2, 2, 0, true);
            Check(contiguous[2 * 10 + 2] && contiguous[4 * 10 + 4] && !contiguous[7 * 10 + 7], "magic wand selects only the connected colour region");
            var all = doc.MagicWandMask(2, 2, 0, false);
            Check(all[7 * 10 + 7] && all[2 * 10 + 2] && !all[0], "magic wand without contiguity selects all matching pixels");
            var strict = doc.MagicWandMask(2, 7, 0, true);
            var tolerant = doc.MagicWandMask(2, 7, 10, true);
            Check(!strict[5 * 10 + 5] && tolerant[5 * 10 + 5], "magic wand tolerance widens the colour match");

            SelectionRegion? selection = null;
            void Wand(int x, int y, bool add = false, bool subtract = false)
            {
                var c = Context(doc, Options(tolerance: 0, contiguous: true), selection, r => selection = r);
                c.SelectionAdd = add; c.SelectionSubtract = subtract;
                new MagicWandTool().Begin(c, new SKPoint(x + .5f, y + .5f));
            }
            Wand(2, 2);
            Check(selection is not null && selection.Contains(new SKPoint(2, 2)) && !selection.Contains(new SKPoint(7, 7)), "magic wand tool replaces the selection");
            Wand(7, 7, add: true);
            Check(selection!.Contains(new SKPoint(2, 2)) && selection.Contains(new SKPoint(7, 7)), "Shift+wand adds disconnected pixels to the selection");
            Wand(7, 7, subtract: true);
            Check(selection!.Contains(new SKPoint(2, 2)) && !selection.Contains(new SKPoint(7, 7)), "Ctrl+wand subtracts pixels from the selection");
            doc.ClipRegion = selection;
            var before = doc.Sample(2, 2);
            doc.Edit(canvas => canvas.Clear(SKColors.Red));
            Check(doc.Sample(2, 2) == SKColors.Red && doc.Sample(7, 7) == SKColors.Blue, "wand mask clips painting to the kept region");
            doc.ClipRegion = null;
        }

        // Picker uses secondary on right click; bucket draws with secondary because the context colour is replaced.
        using (var doc = new RasterDocument(8, 8, SKColors.White))
        {
            doc.Edit(canvas => { using var p = new SKPaint { Color = new SKColor(0x11, 0x22, 0x33) }; canvas.DrawRect(1, 1, 2, 2, p); });
            SKColor primary = SKColors.Black, secondary = SKColors.Black;
            var c = Context(doc, Options(), pick: color => primary = color, pickSecondary: color => secondary = color);
            c.Secondary = true;
            new PickerTool().Begin(c, new SKPoint(1, 1));
            Check(secondary == new SKColor(0x11, 0x22, 0x33) && primary == SKColors.Black, "right-click pipette picks the secondary colour without changing the primary");
            c.Secondary = false;
            new PickerTool().Begin(c, new SKPoint(3, 3));
            Check(primary == SKColors.White && secondary == new SKColor(0x11, 0x22, 0x33), "left-click pipette still picks the primary colour");
        }
        using (var vm = new MainViewModel(new TestDialogs()))
        {
            vm.SetPrimaryHex("#AABBCC"); vm.SetSecondaryHex("#112233");
            vm.PickSecondary(new SKColor(0x44, 0x55, 0x66));
            Check(vm.ColorHex == "#AABBCC" && vm.SecondaryColorHex == "#445566", "secondary pipette updates the secondary swatch");
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Wiadro");
            var secondaryContext = Context(vm.Engine, vm.Options with { Color = vm.SecondarySkColor, Opacity = 255 });
            new BucketTool().Begin(secondaryContext, new SKPoint(5, 5));
            Check(vm.Engine.Sample(5, 5) == vm.SecondarySkColor, "bucket uses the secondary colour for a right-button fill");
        }

        // Transparent-background move: secondary/key colour and alpha 0 are skipped; source restores background.
        using (var doc = new RasterDocument(100, 80, SKColors.Blue))
        {
            doc.Edit(canvas => { using var p = new SKPaint { Color = SKColors.Red }; canvas.DrawRect(20, 20, 20, 20, p); });
            var region = SelectionRegion.Rectangle(new SKPoint(10, 10), new SKPoint(50, 50));
            doc.MoveSelection(region, 30, 0, alphaOnly: true, transparentKey: SKColors.Blue);
            Check(doc.Sample(25, 25) == SKColors.Blue && doc.Sample(55, 25).Red > 200 && doc.Sample(75, 25) == SKColors.Blue,
                "transparent move lifts elements off the key-coloured background and restores the vacated area");
        }
        using (var doc = new RasterDocument(100, 80, SKColors.Transparent))
        {
            doc.Edit(canvas => { using var p = new SKPaint { Color = SKColors.Red }; canvas.DrawRect(20, 20, 20, 20, p); });
            var region = SelectionRegion.Rectangle(new SKPoint(10, 10), new SKPoint(50, 50));
            doc.MoveSelection(region, 30, 0, alphaOnly: true, transparentKey: SKColors.White);
            Check(doc.Sample(15, 15).Alpha == 0 && doc.Sample(55, 25).Red > 200, "transparent move keeps a transparent canvas transparent");
        }
        using (var doc = new RasterDocument(100, 80, SKColors.Blue))
        {
            var region = SelectionRegion.Rectangle(new SKPoint(10, 10), new SKPoint(50, 50));
            doc.Edit(canvas => { using var p = new SKPaint { Color = SKColors.Red }; canvas.DrawRect(20, 20, 20, 20, p); });
            doc.BeginMovePreview(region, alphaOnly: true, transparentKey: SKColors.Blue);
            doc.UpdateMovePreview(30, 0);
            using var preview = Render(doc);
            Check(preview.GetPixel(25, 25) == SKColors.Blue && preview.GetPixel(55, 25).Red > 200, "transparent move preview shows the object without the background");
            Check(doc.Sample(25, 25).Red > 200, "transparent move preview leaves the document untouched");
            doc.Cancel();
        }
        using (var vm = new MainViewModel(new TestDialogs()))
        {
            vm.SetSecondaryHex("#0000FF");
            Check(vm.Options.AlphaMove && vm.Options.TransparentKey == vm.SecondarySkColor && vm.Options.Contiguous,
                "tool options use the secondary colour as the transparency key and enable contiguity by default");
        }

        // Selection-only comparison keeps the Text tool limited to true text styling.
        using (var vm = new MainViewModel(new TestDialogs()))
        {
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Zaznaczanie");
            Check(vm.ShowsTransparentMove, "selection tool exposes the transparent-background option");
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Kursor");
            Check(!vm.ShowsTextStyle && !vm.ShowsOpacity, "cursor tool hides style controls without a selected text box");
            vm.SetActiveTextBox(true);
            Check(vm.ShowsTextStyle && vm.ShowsOpacity && !vm.ShowsSize, "cursor tool shows text style only for a selected text box");
            vm.SetActiveTextBox(false);
        }

        // Selection transforms: flip/rotate act inside the selection only and update the region.
        using (var doc = new RasterDocument(80, 60, SKColors.White))
        {
            doc.Edit(canvas =>
            {
                using var red = new SKPaint { Color = SKColors.Red }; canvas.DrawRect(10, 10, 10, 10, red);
                using var blue = new SKPaint { Color = SKColors.Blue }; canvas.DrawRect(50, 40, 10, 10, blue);
            });
            var region = SelectionRegion.Rectangle(new SKPoint(5, 5), new SKPoint(30, 30));
            var updated = doc.TransformSelection(region, ImageTransform.FlipHorizontal);
            Check(doc.Sample(22, 15).Red > 200 && doc.Sample(10, 15) == SKColors.White && doc.Sample(55, 45) == SKColors.Blue,
                "flip transforms only selected pixels and leaves outside pixels untouched");
            var ub = updated.Bounds(doc.Width, doc.Height);
            Check(ub.Left == 5 && ub.Top == 5 && ub.Right == 30 && ub.Bottom == 30, "flip keeps the selection bounds");
            doc.Undo();
            Check(doc.Sample(10, 15).Red > 100 && doc.Sample(22, 15) == SKColors.White, "undo restores pixels after a selection transform");
        }
        using (var doc = new RasterDocument(100, 80, SKColors.White))
        {
            doc.Edit(canvas => { using var red = new SKPaint { Color = SKColors.Red }; canvas.DrawRect(10, 20, 20, 20, red); });
            var region = SelectionRegion.Rectangle(new SKPoint(5, 5), new SKPoint(45, 35));
            var updated = doc.TransformSelection(region, ImageTransform.RotateRight);
            var ub = updated.Bounds(doc.Width, doc.Height);
            Check(ub.Left == 10 && ub.Top == 0 && ub.Right == 40 && ub.Bottom == 40, "rotate 90 updates the selection bounds around its centre");
            Check(doc.Sample(20, 15).Red > 200 && doc.Sample(7, 10) == SKColors.White && doc.Sample(70, 60) == SKColors.White,
                "rotate 90 transforms selected pixels only");
        }
        using (var vm = new MainViewModel(new TestDialogs()))
        {
            vm.Engine.Edit(canvas => { using var red = new SKPaint { Color = SKColors.Red }; canvas.DrawRect(20, 20, 10, 10, red); });
            vm.Selection = SelectionRegion.Rectangle(new SKPoint(10, 10), new SKPoint(50, 50));
            vm.FlipHorizontalCommand.Execute(null);
            var end = DateTime.UtcNow.AddSeconds(5);
            while (vm.IsBusy && DateTime.UtcNow < end) Thread.Sleep(5);
            Check(!vm.IsBusy && vm.Engine.Sample(35, 25).Red > 200 && vm.Engine.Sample(21, 25) == SKColors.White,
                "flip command transforms the active selection only");
            var sb = vm.Selection!.Bounds(vm.Engine.Width, vm.Engine.Height);
            Check(vm.HasSelection && sb.Left == 10 && sb.Right == 50, "flip command keeps the transformed selection active");
            vm.UndoCommand.Execute(null); end = DateTime.UtcNow.AddSeconds(5);
            while (vm.IsBusy && DateTime.UtcNow < end) Thread.Sleep(5);
            Check(vm.Engine.Sample(21, 25).Red > 200, "undo command restores pixels after the selection flip");
        }
        using (var doc = new RasterDocument(120, 60, SKColors.White))
        {
            var id = doc.AddText(new TextObject { X = 10, Y = 10, Text = "A", Color = SKColors.Red, FontSize = 24 });
            var outside = doc.AddText(new TextObject { X = 85, Y = 10, Text = "B", Color = SKColors.Blue, FontSize = 24 });
            var region = SelectionRegion.Rectangle(new SKPoint(5, 5), new SKPoint(40, 40));
            doc.TransformSelection(region, ImageTransform.FlipHorizontal);
            Check(doc.GetText(id) is null && doc.GetText(outside) is not null,
                "selection transform flattens text inside the selection and keeps outside text editable");
            doc.Undo();
            Check(doc.GetText(id) is not null && doc.GetText(outside) is not null, "undo after a selection transform restores editable text");
        }
    }

    sealed class TestDialogs : IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync() => Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync() => Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name) => Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync() => Task.FromResult(SaveDecision.Discard);
        public Task ShowErrorAsync(string message) => Task.CompletedTask;
    }
}
