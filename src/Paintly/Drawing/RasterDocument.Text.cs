using SkiaSharp;

namespace Paintly.Drawing;

/// <summary>Editable text boxes live above the raster layer and take part in undo/redo and export.</summary>
public sealed partial class RasterDocument
{
    private readonly List<TextObject> textObjects = new();

    private TextObject[] CloneTexts() => textObjects.Select(t => t.Clone()).ToArray();
    private void SetTextsLocked(IEnumerable<TextObject> items)
    {
        textObjects.Clear();
        textObjects.AddRange(items.Select(t => t.Clone()));
    }
    private void DrawTextsLocked(SKCanvas canvas, Guid? suppressId = null)
    {
        foreach (var text in textObjects)
            if (text.Id != suppressId && !string.IsNullOrEmpty(text.Text)) TextBoxLayout.Draw(canvas, text);
    }
    /// <summary>Copy of the raster with all text boxes composited on top. Caller owns the bitmap.</summary>
    private SKBitmap CompositeBitmapLocked()
    {
        var copy = bitmap.Copy() ?? throw new OutOfMemoryException();
        try
        {
            if (textObjects.Count > 0) { using var canvas = new SKCanvas(copy); DrawTextsLocked(canvas); }
            return copy;
        }
        catch { copy.Dispose(); throw; }
    }
    public SKBitmap CompositeSnapshot()
    {
        lock (sync) { ObjectDisposedException.ThrowIf(disposed, this); return CompositeBitmapLocked(); }
    }
    /// <summary>Immutable copy of all text boxes for a UI or history transaction.</summary>
    public TextObject[] CaptureTexts() { lock (sync) return CloneTexts(); }
    public IReadOnlyList<TextObject> TextObjects { get { lock (sync) return CloneTexts(); } }
    public TextObject? GetText(Guid id) { lock (sync) return textObjects.FirstOrDefault(t => t.Id == id)?.Clone(); }
    public int TextCount { get { lock (sync) return textObjects.Count; } }

    /// <summary>Live, transient changes used while typing or dragging; call <see cref="CommitTextChange"/> to record history.</summary>
    public void AddTextLive(TextObject text)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (text.Id == Guid.Empty) text.Id = Guid.NewGuid();
            textObjects.Add(text.Clone());
        }
    }
    public bool UpdateTextLive(Guid id, Action<TextObject> update)
    {
        lock (sync)
        {
            if (disposed) return false;
            var text = textObjects.FirstOrDefault(t => t.Id == id);
            if (text is null) return false;
            update(text);
            return true;
        }
    }
    public bool RemoveTextLive(Guid id)
    {
        lock (sync)
        {
            int index = textObjects.FindIndex(t => t.Id == id);
            if (index < 0) return false;
            textObjects.RemoveAt(index);
            return true;
        }
    }
    public void RestoreTextsLive(TextObject[] snapshot) { lock (sync) SetTextsLocked(snapshot); }
    public bool CommitTextChange(TextObject[] before, long beforeRevision)
    {
        lock (sync)
        {
            if (disposed || SameTexts(before, textObjects)) return false;
            undo.AddLast(new State(null, beforeRevision, before.Select(t => t.Clone()).ToArray()));
            Clear(redo);
            revision = ++nextRevision;
            TrimHistory();
            return true;
        }
    }
    /// <summary>Records a complete text insertion in one undo step (mostly for tests and automation).</summary>
    public Guid AddText(TextObject text)
    {
        lock (sync)
        {
            var before = CloneTexts(); long beforeRevision = revision;
            if (text.Id == Guid.Empty) text.Id = Guid.NewGuid();
            textObjects.Add(text.Clone());
            CommitTextChange(before, beforeRevision);
            return text.Id;
        }
    }
    private static bool SameTexts(TextObject[] before, List<TextObject> current)
    {
        if (before.Length != current.Count) return false;
        for (int i = 0; i < before.Length; i++) if (!SameText(before[i], current[i])) return false;
        return true;
    }
    private static bool SameText(TextObject a, TextObject b) =>
        a.Id == b.Id && a.Text == b.Text && a.X == b.X && a.Y == b.Y && a.Width == b.Width && a.Height == b.Height
        && a.FontFamily == b.FontFamily && a.FontSize == b.FontSize && a.Bold == b.Bold && a.Italic == b.Italic
        && a.Color == b.Color && a.Opacity == b.Opacity;
}
