using System.Net.Http;
using Microsoft.Extensions.Logging;

namespace CallReports.Api.Services;

public sealed class KalliopeClient : IKalliopeClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<KalliopeClient> _logger;

    public KalliopeClient(IHttpClientFactory httpClientFactory, ILogger<KalliopeClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<bool> TestConnectionAsync(string host, string login, string password, CancellationToken ct)
    {
        // STEP “serio minimo”: validiamo host e che sia raggiungibile.
        // (La verifica credenziali vera la faremo quando avremo la doc API Kalliope.)

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(login) ||
            string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        if (!Uri.TryCreate(host.Trim(), UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
        {
            _logger.LogWarning("Host non valido: {Host}", host);
            return false;
        }

        // Normalizziamo a root (es. https://centralino.../)
        var pingUri = new Uri(baseUri.GetLeftPart(UriPartial.Authority) + "/");

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(8);

            using var req = new HttpRequestMessage(HttpMethod.Get, pingUri);

            // Non usiamo credenziali qui perché non sappiamo ancora come autentica Kalliope.
            // Vogliamo solo sapere se l’host risponde.
            using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);

            // Se risponde (anche 401/403) vuol dire che l’host è raggiungibile.
            // 2xx/3xx -> ok pieno; 401/403 -> ok "host vivo" (credenziali potrebbero essere necessarie).
            if ((int)resp.StatusCode >= 200 && (int)resp.StatusCode <= 399)
                return true;

            if (resp.StatusCode == System.Net.HttpStatusCode.Unauthorized ||
                resp.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return true;

            _logger.LogWarning("Host raggiunto ma risposta non OK. Url={Url} Status={Status}",
                pingUri, (int)resp.StatusCode);

            return false;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Timeout/cancellazione durante ping host: {Url}", pingUri);
            throw; // AuthController lo trasforma in 504
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore durante ping host: {Url}", pingUri);
            return false;
        }
    }
}