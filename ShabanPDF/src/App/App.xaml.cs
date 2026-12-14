using System.IO;
using System.Windows;
namespace Shaban.App;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Used by the build pipeline: open and render a file, then exit with 0 or 1.
        if (e.Args.Length == 2 && e.Args[0] == "--smoke-test")
        {
            try
            {
                var doc = await PdfDocumentService.OpenAsync(e.Args[1]);
                await doc.RenderAsync(0, 96);
                new MainWindow(null, restore: false).Show();
                Shutdown(0);
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(Path.GetTempPath(), "shaban-smoke.log"), ex.ToString());
                Shutdown(1);
            }
            return;
        }
        DispatcherUnhandledException += (_, a) =>
        {
            MessageBox.Show(a.Exception.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            a.Handled = true;
        };
        new MainWindow(e.Args.FirstOrDefault(), restore: true).Show();
    }
}
