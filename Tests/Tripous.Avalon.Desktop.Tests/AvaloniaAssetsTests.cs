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
    /// Checks that every embedded light PNG has a matching dark resource and vice versa.
    /// </summary>
    [Fact]
    public void EmbeddedIconPalettesMatch()
    {
        const string Light = "Tripous.Images.";
        const string Dark = "Tripous.DarkImages.";
        string[] Names = typeof(TripousImages).Assembly.GetManifestResourceNames();
        string[] Files = Names.Where(Name => Name.StartsWith(Light, StringComparison.Ordinal))
            .Select(Name => Name[Light.Length..]).Order().ToArray();
        Assert.NotEmpty(Files);
        Assert.Equal(Files, Names.Where(Name => Name.StartsWith(Dark, StringComparison.Ordinal))
            .Select(Name => Name[Dark.Length..]).Order());
        foreach (string FileName in Files)
        {
            using (Stream Original = TripousImages.Open(FileName))
            {
                using (Stream Alternate = TripousImages.Open(FileName, true))
                {
                    byte[] Header = new byte[24];
                    byte[] DarkHeader = new byte[24];
                    Original.ReadExactly(Header);
                    Alternate.ReadExactly(DarkHeader);
                    Assert.Equal(Header, DarkHeader);
                }
            }
        }
        Assert.Null(TripousImages.Open("dark/table.png"));
        Assert.Null(TripousImages.Open("../table.png", true));
    }

    /// <summary>
    /// Checks live changes for common, XAML and local icons without replacing the controls.
    /// </summary>
    [Fact]
    public async Task SwitchesOpenToolBarIcons()
    {
        using (HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(AvaloniaAssetsTests)))
        {
            await Session.Dispatch(() =>
            {
                string[] PreviousThemes = Ui.SupportedThemes;
                Ui.SupportedThemes = Ui.StandardThemes;
                Ui.ApplyTheme("Light");
                Image Common = AvaloniaAssets.FindImage32("table_add.png");
                Image Small = AvaloniaAssets.FindImage16("folder16.png");
                Image Other = AvaloniaAssets.FindImage16("pair.png");
                DbConnectionExplorerControl Explorer = new();
                Image FromXaml = Assert.IsType<Image>(Explorer.FindControl<Button>("btnInsert").Content);
                Window Window = new()
                {
                    Content = new StackPanel { Children = { Common, Small, Other, Explorer } }
                };
                Window.Show();
                try
                {
                    Image[] Icons = [Common, Small, FromXaml];
                    var Light = Icons.Select(Item => Assert.IsType<Bitmap>(Item.Source)).ToArray();
                    var Original = Other.Source;
                    Ui.ApplyTheme("Dark");
                    var Dark = Icons.Select(Item => Assert.IsType<Bitmap>(Item.Source)).ToArray();
                    for (int Index = 0; Index < Icons.Length; Index++)
                    {
                        Assert.NotSame(Light[Index], Dark[Index]);
                        Assert.Equal(Light[Index].PixelSize, Dark[Index].PixelSize);
                    }
                    foreach (string Theme in new[] { "Slate", "Forest", "Coffee" })
                    {
                        Ui.ApplyTheme(Theme);
                        Assert.Equal(Dark, Icons.Select(Item => Item.Source));
                    }
                    Ui.ApplyTheme("Light");
                    Assert.Equal(Light, Icons.Select(Item => Item.Source));
                    Assert.Same(Original, Other.Source);
                    Assert.True(AvaloniaAssets.SetImage(Common, "accept.png"));
                    var Replacement = Common.Source;
                    Ui.ApplyTheme("Forest");
                    Assert.NotSame(Replacement, Common.Source);
                    Assert.NotSame(Dark[0], Common.Source);
                    Ui.ApplyTheme("Light");
                    Assert.Same(Replacement, Common.Source);
                    Assert.True(AvaloniaAssets.SetImage(Common, "pair.png"));
                    var Custom = Common.Source;
                    Ui.ApplyTheme("Dark");
                    Assert.Same(Custom, Common.Source);
                    Assert.Empty(Common.Resources.MergedDictionaries);
                }
                finally
                {
                    Window.Close();
                    Ui.ApplyTheme("Default");
                    Ui.SupportedThemes = PreviousThemes;
                }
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
