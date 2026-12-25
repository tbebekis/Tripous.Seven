using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Xunit;

namespace Tripous.Avalon.Desktop.Tests;

/// <summary>
/// Checks the source bitmap independently of the image control's display size.
/// </summary>
public class AvaloniaAssetsTests
{
    /// <summary>
    /// Configures a headless application with real bitmap decoding.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<Application>().UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }

    /// <summary>
    /// Checks the original dimensions of an icon loaded from an Avalonia resource.
    /// </summary>
    static void CheckSource(Image Image, int Size)
    {
        using (Bitmap Bitmap = Assert.IsType<Bitmap>(Image.Source))
        {
            Assert.Equal(new PixelSize(Size, Size), Bitmap.PixelSize);
        }
    }

    /// <summary>
    /// Tests size preference, fallback, unsized search and common icon precedence.
    /// </summary>
    [Fact]
    public async Task FindsPreferredIconSize()
    {
        using (HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(AvaloniaAssetsTests)))
        {
            await Session.Dispatch(() =>
            {
                CheckSource(AvaloniaAssets.FindImage16("pair.png"), 16);
                CheckSource(AvaloniaAssets.FindImage32("pair.png"), 32);
                CheckSource(AvaloniaAssets.FindImage("pair.png"), 32);
                CheckSource(AvaloniaAssets.FindImage("pair.png", new Size(16, 16)), 16);
                CheckSource(AvaloniaAssets.FindImage16("only32.png"), 32);
                CheckSource(AvaloniaAssets.FindImage32("only16.png"), 16);
                CheckSource(AvaloniaAssets.FindImage16("Tripous.jpg"), 600);
                CheckSource(AvaloniaAssets.FindImage16("database.png"), 32);
                Image Target = new() { Width = 16, Height = 16 };
                Assert.True(AvaloniaAssets.SetImage(Target, "pair.png"));
                CheckSource(Target, 16);
                Assert.Null(AvaloniaAssets.FindImage16("absent-test-icon.png"));
            }, CancellationToken.None);
        }
    }
}
