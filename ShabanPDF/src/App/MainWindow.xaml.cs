using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Shaban.Core;
namespace Shaban.App;

public sealed class Thumbnail(int number) : INotifyPropertyChanged
{
    private BitmapSource? _image;
    public int Number { get; } = number;
    public BitmapSource? Image
    {
        get => _image;
        set { _image = value; PropertyChanged?.Invoke(this, new(nameof(Image))); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}

public partial class MainWindow : Window
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShabanPDF", "settings.json");

    private readonly Settings _settings = Settings.Load(SettingsPath);
    private readonly ViewState _view = new();
    private PdfDocumentService? _doc;
    private string? _path;
    private int _renderVersion, _openVersion;

    public MainWindow(string? file, bool restore)
    {
        InitializeComponent();
        _view.Zoom = _settings.Zoom;
        _view.TwoPages = _settings.TwoPages;
        Drop += async (_, e) =>
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0 &&
                files[0].EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                await OpenFile(files[0], 0);
        };
        PreviewKeyDown += OnKey;
        Closing += (_, _) => { if (restore) SaveState(); };
        Loaded += async (_, _) =>
        {
            if (file is not null) await OpenFile(file, 0);
            else if (restore && File.Exists(_settings.LastFile)) await OpenFile(_settings.LastFile!, _settings.LastPage);
        };
    }

    private async Task OpenFile(string path, int page)
    {
        PdfDocumentService doc;
        try { doc = await PdfDocumentService.OpenAsync(path); }
        catch (Exception ex)
        {
            MessageBox.Show(this, "تعذر فتح الملف:\n" + ex.Message, "خطأ");
            return;
        }
        var version = ++_openVersion;
        _doc = doc; _path = path;
        _view.Load(doc.PageCount, page);
        Title = Path.GetFileName(path) + " – Shaban Interactive PDF";
        var thumbs = Enumerable.Range(1, doc.PageCount).Select(n => new Thumbnail(n)).ToList();
        Thumbnails.ItemsSource = thumbs;
        await Refresh();
        SaveState();
        foreach (var thumb in thumbs)
        {
            if (version != _openVersion) return;
            try { thumb.Image = await doc.RenderAsync(thumb.Number - 1, 24); }
            catch (Exception) { /* a damaged page keeps an empty thumbnail */ }
        }
    }

    private async Task Refresh()
    {
        if (_doc is null) return;
        var version = ++_renderVersion;
        var doc = _doc;
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var dpi = (int)Math.Min(300, 96 * _view.Zoom * scale);
        var images = new List<Image>();
        foreach (var i in _view.VisiblePages())
        {
            var bitmap = await doc.RenderAsync(i, dpi);
            if (version != _renderVersion) return; // a newer request replaced this one
            images.Add(new Image
            {
                Source = bitmap,
                Width = doc.PageSizes[i].Width * 96 / 72 * _view.Zoom,
                Height = doc.PageSizes[i].Height * 96 / 72 * _view.Zoom,
                Margin = new Thickness(8)
            });
        }
        Pages.Children.Clear();
        images.ForEach(x => Pages.Children.Add(x));
        Viewer.ScrollToTop();
        PageLabel.Text = $"{_view.Page + 1} من {_view.PageCount}";
        Thumbnails.SelectedIndex = _view.Page;
        Thumbnails.ScrollIntoView(Thumbnails.SelectedItem);
    }

    private void SaveState()
    {
        _settings.LastFile = _path ?? _settings.LastFile;
        if (_path is not null) _settings.LastPage = _view.Page;
        _settings.Zoom = _view.Zoom;
        _settings.TwoPages = _view.TwoPages;
        try { _settings.Save(SettingsPath); } catch (IOException) { }
    }

    private async Task Change(Action action) { action(); await Refresh(); SaveState(); }

    private async void Open_Click(object sender, RoutedEventArgs e) => await PickFile();
    private async Task PickFile()
    {
        var dialog = new OpenFileDialog { Filter = "PDF|*.pdf" };
        if (dialog.ShowDialog(this) == true) await OpenFile(dialog.FileName, 0);
    }
    private async void Next_Click(object sender, RoutedEventArgs e) => await Change(_view.Next);
    private async void Previous_Click(object sender, RoutedEventArgs e) => await Change(_view.Previous);
    private async void ZoomIn_Click(object sender, RoutedEventArgs e) => await Change(() => _view.Zoom *= 1.2);
    private async void ZoomOut_Click(object sender, RoutedEventArgs e) => await Change(() => _view.Zoom /= 1.2);
    private async void TwoPages_Click(object sender, RoutedEventArgs e) => await Change(() => _view.TwoPages = !_view.TwoPages);
    private async void FitWidth_Click(object sender, RoutedEventArgs e)
    {
        if (_doc is null) return;
        var width = _view.VisiblePages().Sum(i => _doc.PageSizes[i].Width * 96 / 72 + 16);
        await Change(() => _view.Zoom = (Viewer.ActualWidth - 30) / width);
    }
    private async void Thumbnails_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var i = Thumbnails.SelectedIndex;
        if (i >= 0 && !_view.VisiblePages().Contains(i)) await Change(() => _view.GoTo(i));
    }
    private void FullScreen_Click(object sender, RoutedEventArgs e) => ToggleFullScreen();
    private void ToggleFullScreen()
    {
        var full = WindowStyle != WindowStyle.None;
        WindowState = WindowState.Normal; // required so the taskbar is covered
        WindowStyle = full ? WindowStyle.None : WindowStyle.SingleBorderWindow;
        WindowState = WindowState.Maximized;
        Thumbnails.Visibility = full ? Visibility.Collapsed : Visibility.Visible;
    }
    private void DeviceCheck_Click(object sender, RoutedEventArgs e) => new DeviceCheckWindow { Owner = this }.Show();

    private async void OnKey(object sender, KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers == ModifierKeys.Control;
        if (e.Key == Key.F11) ToggleFullScreen();
        else if (e.Key == Key.Escape && WindowStyle == WindowStyle.None) ToggleFullScreen();
        else if (ctrl && e.Key == Key.O) await PickFile();
        else if (e.Key is Key.PageDown or Key.Left) await Change(_view.Next);
        else if (e.Key is Key.PageUp or Key.Right) await Change(_view.Previous);
        else if (ctrl && e.Key is Key.OemPlus or Key.Add) await Change(() => _view.Zoom *= 1.2);
        else if (ctrl && e.Key is Key.OemMinus or Key.Subtract) await Change(() => _view.Zoom /= 1.2);
        else return;
        e.Handled = true;
    }
}
