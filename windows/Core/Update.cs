using System.Text;
using System.Text.Json;
using Chaos.NaCl;

namespace Jumpscare;

/// <summary>A newer version, as described by the feed on GitHub.</summary>
public sealed record Update(Version Version, Uri Url, string Sha256)
{
    /// <summary>
    /// Reads the feed: a signature on the first line, and the JSON it signs on the second.
    /// Null if it isn't signed with our key, which also keeps out a changed download, since
    /// the signed part holds the download's hash.
    /// </summary>
    public static Update? Parse(string feed, string publicKey)
    {
        try
        {
            if (feed.Split('\n', 2) is not [var signature, var json]) return null;
            var signed = Encoding.UTF8.GetBytes(json);
            if (!Ed25519.Verify(Convert.FromBase64String(signature), signed, Convert.FromBase64String(publicKey)))
                return null;
            var update = JsonSerializer.Deserialize<Update>(signed, JsonSerializerOptions.Web);
            return update is { Version: not null, Url: not null, Sha256: not null } ? update : null;
        }
        catch (Exception error) when (error is FormatException or JsonException or ArgumentException)
        {
            return null;
        }
    }
}
