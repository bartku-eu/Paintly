using Paintly.Brushes;
using Paintly.ViewModels;
using Paintly.Services;
using SkiaSharp;

static class StrokeLatencyChecks
{
    static void Check(bool ok,string label) { if(!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }

    public static void Run()
    {
        // The smoothed tip must stay under the pen instead of trailing it. The bound is expressed
        // in document pixels, so the same code is checked at the slowest and fastest pen event rates.
        foreach (float bound in new[] { 2f, 2.86f })
        foreach (int rate in new[] { 60, 120, 240 })
        {
            var path = new StrokePath(new(0,50), 1, 100,
                (point, _, _) => { }, 1, bound);
            float farthest = 0;
            float step = 900f / rate; // 900 document px per second
            for (float x = step; x <= 900; x += step)
            {
                path.Move(new(x, 50));
                farthest = Math.Max(farthest, path.VisualLag);
            }
            // One extra document pixel is the raw sample not yet consumed by the 1 px sampler.
            Check(farthest <= bound + 1.01f,
                $"stabilized tip stays within {bound:0.##} px at {rate} Hz (measured {farthest:0.###} px)");
        }

        // The bound must not sacrifice the anti-jitter contract at the high stabilization preset.
        List<SKPoint> Samples(float strength, float bound)
        {
            var samples = new List<SKPoint>();
            var path = new StrokePath(new(0, 50), 1, strength, (p, _, _) => samples.Add(p), 1, bound);
            for (int x = 4; x <= 400; x += 4) path.Move(new(x, 50 + (x % 8 == 0 ? 5 : -5)));
            path.Finish(new(400.3f, 53.7f));
            return samples;
        }
        double Jitter(List<SKPoint> p) => p.Where(p => p.X > 50 && p.X < 350).Average(p => Math.Pow(p.Y - 50, 2));
        var raw = Samples(0, float.PositiveInfinity);
        var bounded = Samples(85, 2f);
        Check(Jitter(bounded) < Jitter(raw) * .25,
            $"bounded stabilization still removes at least 75% of hand jitter ({Jitter(bounded) / Jitter(raw):P0} of raw)");
        Check(SKPoint.Distance(bounded[^1], new(400.3f, 53.7f)) < .001,
            "bounded stabilization still reaches the actual release point");

        // Zoom-aware limit: one physical screen pixel regardless of canvas scale.
        foreach (var (zoom, expected) in new[] { (35.0, 2.857), (100.0, 1.0), (150.0, 0.667) })
        {
            using var vm = new MainViewModel(new Dialogs()) { Zoom = zoom };
            Check(Math.Abs(vm.Options.MaxVisualLag - expected) < .01,
                $"visual lag limit follows {zoom:0}% zoom ({vm.Options.MaxVisualLag:0.###} document px)");
        }

        // A finished short stroke still ends exactly at the release sample.
        var shortPath = new StrokePath(new(10, 10), 2, 100, (_, _, _) => { }, 1, 2);
        shortPath.Move(new(10.1f, 10.2f)); shortPath.Finish(new(10.3f, 10.4f));
        Check(shortPath.Position == new SKPoint(10.3f, 10.4f), "bounded smoothing keeps the subpixel release endpoint");
    }

    sealed class Dialogs : IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync() => Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync() => Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name) => Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync() => Task.FromResult(SaveDecision.Cancel);
        public Task ShowErrorAsync(string message) => Task.CompletedTask;
    }
}
