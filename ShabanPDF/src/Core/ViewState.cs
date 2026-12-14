namespace Shaban.Core;

/// <summary>Page and zoom state, independent of any UI.</summary>
public sealed class ViewState
{
    public const double MinZoom = 0.25, MaxZoom = 4.0;
    public int PageCount { get; private set; }
    public int Page { get; private set; }
    public bool TwoPages { get; set; }
    private double _zoom = 1;
    public double Zoom { get => _zoom; set => _zoom = Math.Clamp(value, MinZoom, MaxZoom); }

    public void Load(int pageCount, int page = 0) { PageCount = Math.Max(0, pageCount); GoTo(page); }
    public void GoTo(int page) => Page = Math.Clamp(page, 0, Math.Max(0, PageCount - 1));
    public void Next() { if (Page + Step < PageCount) Page += Step; }
    public void Previous() => GoTo(Page - Step);
    private int Step => TwoPages ? 2 : 1;

    public IEnumerable<int> VisiblePages()
    {
        for (var i = Page; i < Math.Min(PageCount, Page + Step); i++) yield return i;
    }
}
