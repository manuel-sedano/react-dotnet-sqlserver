namespace Template.Security;

// Local Compose only: preserve the public issuer in tokens and browser redirects,
// but reach the same Keycloak instance over its internal Docker address.
internal sealed class LocalBackchannelHandler : DelegatingHandler
{
    private readonly Uri _public;
    private readonly Uri _internal;

    public LocalBackchannelHandler(string authority, string internalBase)
        : base(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = false })
    {
        _public = new Uri(authority);
        _internal = new Uri(internalBase);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri!;
        if (uri.Scheme == _public.Scheme && uri.Host == _public.Host && uri.Port == _public.Port)
        {
            request.RequestUri = new UriBuilder(uri) { Scheme = _internal.Scheme, Host = _internal.Host, Port = _internal.Port }.Uri;
        }
        return base.SendAsync(request, cancellationToken);
    }
}
