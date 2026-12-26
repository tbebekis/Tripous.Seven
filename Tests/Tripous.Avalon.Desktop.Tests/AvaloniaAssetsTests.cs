using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Tripous.Data;
using Xunit;

namespace Tripous.Avalon.Desktop.Tests;

/// <summary>
/// Checks the source bitmap independently of the image control's display size.
/// </summary>
[Collection("Desktop session")]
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

    /// <summary>
    /// Verifies the icons on table columns, indexes, constraints, triggers and view columns.
    /// </summary>
    [Fact]
    public async Task ExplorerShowsMetadataIcons()
    {
        string Name = $"icons-{Guid.NewGuid():N}";
        string FilePath = Path.Combine(Path.GetTempPath(), Name + ".db");
        DbConnectionInfo Info = new() { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" };
        try
        {
            SqlStore Store = new(Info);
            Store.ExecSql("CREATE TABLE Sample (Id INTEGER PRIMARY KEY, Code TEXT)");
            Store.ExecSql("CREATE INDEX IX_Sample_Code ON Sample(Code)");
            Store.ExecSql(@"CREATE TRIGGER TR_Sample AFTER INSERT ON Sample
                            BEGIN
                                UPDATE Sample SET Code = 'new' WHERE Id = NEW.Id;
                            END");
            Store.ExecSql("CREATE VIEW SampleView AS SELECT Code FROM Sample");
            Info.Schema.Load();
            using (HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(AvaloniaAssetsTests)))
            {
                await Session.Dispatch(() =>
                {
                    DbConnectionExplorerControl Explorer = new();
                    Explorer.SetConnections([Info]);
                    TreeView Tree = Explorer.FindControl<TreeView>("tv");
                    TreeViewItem Root = Assert.Single(Tree.Items.Cast<TreeViewItem>());
                    var Folders = Root.Items.Cast<TreeViewItem>()
                        .SelectMany(Group => Group.Items.Cast<TreeViewItem>())
                        .SelectMany(Node => Node.Items.Cast<TreeViewItem>()).ToList();
                    Assert.Equal(5, Folders.Count);
                    foreach (TreeViewItem Folder in Folders)
                    {
                        Assert.NotEmpty(Folder.Items);
                        foreach (TreeViewItem Leaf in Folder.Items)
                        {
                            StackPanel Header = Assert.IsType<StackPanel>(Leaf.Header);
                            CheckSource(Assert.Single(Header.Children.OfType<Image>()), 16);
                        }
                    }
                }, CancellationToken.None);
            }
        }
        finally
        {
            DbSchemas.Remove(Name);
            File.Delete(FilePath);
        }
    }
}
