namespace Tripous;

/// <summary>
/// Opens the common PNG icons embedded in the Tripous assembly.
/// </summary>
static public class TripousImages
{
    /// <summary>
    /// Opens an icon by file name. The caller owns the returned stream.
    /// </summary>
    static public Stream Open(string FileName)
    {
        if (string.IsNullOrEmpty(FileName) || FileName.IndexOfAny(['/', '\\']) >= 0
            || !FileName.EndsWith(".png", StringComparison.Ordinal))
        {
            return null;
        }

        return typeof(TripousImages).Assembly.GetManifestResourceStream("Tripous.Images." + FileName);
    }
}
