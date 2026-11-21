using AcudeMonitor.Api.Authentication;
using AcudeMonitor.Api.Contracts.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AcudeMonitor.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthenticationService _authenticationService;
    private readonly TokenService _tokenService;
    private readonly JwtOptions _jwtOptions;

    public AuthController(
        AuthenticationService authenticationService, TokenService tokenService,
        IOptions<JwtOptions> options)
    {
        _authenticationService = authenticationService;
        _tokenService = tokenService;
        _jwtOptions = options.Value;
    }

    [AllowAnonymous]
    [HttpPost("token")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public IActionResult Login([FromBody] TokenRequest request)
    {
        var identity = _authenticationService.Authenticate(
            request.Username,
            request.Secret);

        if (identity is null)
            return Unauthorized();

        var token = _tokenService.GenerateToken(
            identity.Username,
            identity.Role);

        var response = new TokenResponse
        {
            Token = token,
            ExpirationInSeconds = _jwtOptions.ExpirationInMinutes * 60
        };

        return Ok(response);
    }
}
