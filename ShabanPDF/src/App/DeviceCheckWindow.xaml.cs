using System.Windows;
using System.Windows.Input;
namespace Shaban.App;

/// <summary>Reports what Windows actually sends for this board; nothing is assumed.</summary>
public partial class DeviceCheckWindow : Window
{
    private sealed class Seen
    {
        public float Min = 1, Max;
        public bool Inverted, Button;
        public readonly HashSet<float> Levels = [];
    }
    private readonly Dictionary<TabletDeviceType, Seen> _seen = [];
    private readonly HashSet<int> _down = [];
    private int _maxContacts;

    public DeviceCheckWindow()
    {
        InitializeComponent();
        Ink.PreviewStylusDown += (_, e) => { _down.Add(e.StylusDevice.Id); Record(e); };
        Ink.PreviewStylusMove += (_, e) => Record(e);
        Ink.PreviewStylusUp += (_, e) => _down.Remove(e.StylusDevice.Id);
        Render();
    }

    private void Record(StylusEventArgs e)
    {
        var device = e.StylusDevice;
        var type = device.TabletDevice.Type;
        if (!_seen.TryGetValue(type, out var s)) _seen[type] = s = new Seen();
        foreach (var p in e.GetStylusPoints(Ink))
        {
            s.Min = Math.Min(s.Min, p.PressureFactor);
            s.Max = Math.Max(s.Max, p.PressureFactor);
            s.Levels.Add(p.PressureFactor);
        }
        s.Inverted |= device.Inverted;
        s.Button |= device.StylusButtons.Any(b =>
            b.StylusButtonState == StylusButtonState.Down && b.Guid != StylusPointProperties.TipButton.Id);
        _maxContacts = Math.Max(_maxContacts, _down.Count);
        Render();
    }

    private void Render()
    {
        var lines = new List<string> { "الأجهزة التي يعلنها ويندوز:" };
        foreach (TabletDevice t in Tablet.TabletDevices)
            lines.Add($"• {t.Name} ({(t.Type == TabletDeviceType.Stylus ? "قلم" : "لمس")})");
        foreach (var (type, s) in _seen)
        {
            lines.Add(type == TabletDeviceType.Stylus ? "\n— وصل كقلم —" : "\n— وصل كلمس —");
            lines.Add($"الضغط: {s.Min:0.00} إلى {s.Max:0.00} ({s.Levels.Count} قيمة)");
            lines.Add("الطرف الخلفي: " + (s.Inverted ? "مكتشف" : "لم يُكتشف"));
            lines.Add("زر القلم: " + (s.Button ? "مكتشف" : "لم يُكتشف"));
        }
        lines.Add($"\nأقصى تلامس في وقت واحد: {_maxContacts}");
        Report.Text = string.Join("\n", lines);
    }
}
