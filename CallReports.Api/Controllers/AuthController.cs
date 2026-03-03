using CallReports.Api.Infrastructure;
using CallReports.Api.Models;
using CallReports.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CallReports.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IKalliopeClient _kalliopeClient;
    private readonly ISessionStore _sessionStore;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IKalliopeClient kalliopeClient,
        ISessionStore sessionStore,
        ILogger<AuthController> logger)
    {
        _kalliopeClient = kalliopeClient;
        _sessionStore = sessionStore;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        // Validazioni base "terra terra"
        if (string.IsNullOrWhiteSpace(request.Host) ||
            string.IsNullOrWhiteSpace(request.Login) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Host, login e password sono obbligatori." });
        }

        bool ok;
        try
        {
            ok = await _kalliopeClient.TestConnectionAsync(request.Host, request.Login, request.Password, ct);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Login timeout/canceled. Host={Host} Login={Login}", request.Host, request.Login);
            return StatusCode(504, new { message = "Timeout durante la connessione al centralino." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore tecnico durante il login. Host={Host} Login={Login}", request.Host, request.Login);
            return StatusCode(502, new { message = "Errore durante la connessione al centralino." });
        }

        if (!ok)
        {
            return Unauthorized(new { message = "Credenziali errate o host non raggiungibile." });
        }

        var sessionId = Guid.NewGuid().ToString("N");

        _sessionStore.Save(new SessionInfo
        {
            SessionId = sessionId,
            Host = request.Host.Trim(),
            Login = request.Login.Trim(),
            Password = request.Password // temporaneo
        });

        return Ok(new LoginResponse { SessionId = sessionId });
    }

    [HttpPost("logout")]
    public IActionResult Logout([FromBody] LogoutRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SessionId))
            return BadRequest(new { message = "sessionId è obbligatorio." });

        _sessionStore.Invalidate(request.SessionId);
        return Ok(new { message = "Logout effettuato." });
    }
}