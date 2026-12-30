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
        return Open(FileName, false);
    }
    /// <summary>
    /// Opens the requested palette of a common icon. The caller owns the stream.
    /// </summary>
    static public Stream Open(string FileName, bool Dark)
    {
        if (string.IsNullOrEmpty(FileName) || FileName.IndexOfAny(['/', '\\']) >= 0
            || !FileName.EndsWith(".png", StringComparison.Ordinal))
        {
            return null;
        }

        string Prefix = Dark ? "Tripous.DarkImages." : "Tripous.Images.";
        return typeof(TripousImages).Assembly.GetManifestResourceStream(Prefix + FileName);
    }
}
