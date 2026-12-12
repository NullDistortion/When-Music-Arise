namespace WhenMusicArise.Infrastructure.Sources;

internal static class MediaSourceHostMatcher
{
    public static bool IsHttp(Uri uri) =>
        uri.IsAbsoluteUri &&
        (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
         string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase));

    public static bool HostMatches(Uri uri, params string[] domains)
    {
        if (!uri.IsAbsoluteUri || string.IsNullOrWhiteSpace(uri.Host))
        {
            return false;
        }

        var host = uri.Host.TrimEnd('.');

        foreach (var domain in domains)
        {
            if (string.Equals(host, domain, StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith($".{domain}", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool HasQueryParameter(Uri uri, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(uri.Query))
        {
            return false;
        }

        var query = uri.Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equalsIndex = pair.IndexOf('=', StringComparison.Ordinal);
            var name = equalsIndex < 0 ? pair : pair[..equalsIndex];

            if (string.Equals(
                    Uri.UnescapeDataString(name),
                    parameterName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
