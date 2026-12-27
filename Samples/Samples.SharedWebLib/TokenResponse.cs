namespace Samples.SharedWebLib;

/// <summary>
/// Returns the current access and refresh credentials to the client.
/// </summary>
public sealed record TokenResponse
{
    // ● constructor
    /// <summary>
    /// Initializes a new TokenResponse instance.
    /// </summary>
    public TokenResponse(string AccessToken, string RefreshToken, int ExpiresIn)
    {
        this.AccessToken = AccessToken;
        this.RefreshToken = RefreshToken;
        this.ExpiresIn = ExpiresIn;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(out string AccessToken, out string RefreshToken, out int ExpiresIn)
    {
        AccessToken = this.AccessToken;
        RefreshToken = this.RefreshToken;
        ExpiresIn = this.ExpiresIn;
    }

    // ● properties
    /// <summary>
    /// Gets the access token.
    /// </summary>
    public string AccessToken { get; init; }
    /// <summary>
    /// Gets the refresh token.
    /// </summary>
    public string RefreshToken { get; init; }
    /// <summary>
    /// Gets the expires in.
    /// </summary>
    public int ExpiresIn { get; init; }
}
