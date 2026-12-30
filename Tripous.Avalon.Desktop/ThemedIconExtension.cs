namespace Tripous.Avalon.Desktop;

/// <summary>
/// Supplies a live icon binding while keeping TripousIcon available for static bitmap consumers.
/// </summary>
internal sealed class ThemedIconExtension
{
    /// <summary>
    /// Gets or sets the embedded PNG file name.
    /// </summary>
    public string FileName { get; set; }
    /// <summary>
    /// Uses the same local resource binding as icons loaded through AvaloniaAssets.
    /// </summary>
    public object ProvideValue(IServiceProvider Services)
    {
        TripousIconExtension Icon = new() { FileName = FileName };
        Bitmap Light = Icon.ProvideValue();
        if (Services.GetService(typeof(Avalonia.Markup.Xaml.IProvideValueTarget)) is Avalonia.Markup.Xaml.IProvideValueTarget Target
            && Target.TargetObject is Image Image)
        {
            return AvaloniaAssets.IconBinding(Image, Light, () => TripousImages.Open(FileName, true));
        }
        return Light;
    }
}
