namespace Tripous.Avalon.Desktop;

/// <summary>
/// Loads a common Tripous icon for an Avalonia XAML image source.
/// </summary>
public sealed class TripousIconExtension
{
    /// <summary>
    /// Creates a bitmap from the named resource in the Tripous assembly.
    /// </summary>
    public Bitmap ProvideValue()
    {
        using (Stream Source = TripousImages.Open(FileName))
        {
            if (Source == null)
            {
                throw new InvalidOperationException($"Tripous icon '{FileName}' was not found.");
            }

            return new Bitmap(Source);
        }
    }

    /// <summary>
    /// Gets or sets the embedded PNG file name.
    /// </summary>
    public string FileName { get; set; }
}
