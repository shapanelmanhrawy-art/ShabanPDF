using Shaban.Core;

var failed = 0;
void Check(bool ok, string name) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}"); if (!ok) failed++; }

var v = new ViewState(); v.Load(5, 99);
Check(v.Page == 4, "page is clamped to the last page");
v.Next(); Check(v.Page == 4, "next stops at the end");
v.GoTo(0); v.Previous(); Check(v.Page == 0, "previous stops at the start");
v.TwoPages = true; v.Next(); Check(v.Page == 2, "two page mode steps by two");
v.GoTo(4); Check(v.VisiblePages().SequenceEqual(new[] { 4 }), "last odd page shows alone");
v.Zoom = 100; Check(v.Zoom == ViewState.MaxZoom, "zoom is clamped");

var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "settings.json");
new Settings { LastFile = "كتاب.pdf", LastPage = 7 }.Save(path);
var s = Settings.Load(path);
Check(s.LastFile == "كتاب.pdf" && s.LastPage == 7, "settings round trip");
File.WriteAllText(path, "{broken");
Check(Settings.Load(path).LastFile is null, "corrupt settings fall back to defaults");
return failed;
