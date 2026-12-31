using API.DB;
using API.DTOs.Auth;
using API.Models;
using API.Regras;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AuthController(DBContext dbContext, IConfiguration configuration, PausaAutomaticaProcessor pausaAutomatica) : ControllerBase
    {

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var usuario = await Usuario.AutenticarAsync(dbContext, request.Login, request.Senha);
            if (usuario == null)
                return Unauthorized(new { erro = "Login ou senha invalidos." });

            var jwtKey = configuration["Jwt:Key"] ?? "***REMOVED***";
            var jwtIssuer = configuration["Jwt:Issuer"] ?? "ASMTasks";
            var jwtAudience = configuration["Jwt:Audience"] ?? "ASMTasks.Frontend";

            var agora = DateTime.Now;
            var expiresAt = agora.ToUniversalTime() + LimiteDaTarefa.Duracao(configuration);
            var token = GerarToken(usuario, jwtKey, jwtIssuer, jwtAudience, expiresAt);

            // ETP-24: o limite das tarefas em andamento passa a ser o desta sessão.
            await pausaAutomatica.RenovarSessaoAsync(usuario.Id, usuario.ColaboradorId, agora, HttpContext.RequestAborted);

            // SameSite=None é necessário quando frontend e backend estão em origens distintas (dev).
            // Em produção, com mesmo domínio, defina Jwt:SameSite=Strict no appsettings.
            var sameSiteConfig = configuration["Jwt:SameSite"] ?? "None";
            var sameSiteMode = sameSiteConfig.Equals("Strict", StringComparison.OrdinalIgnoreCase)
                ? SameSiteMode.Strict
                : sameSiteConfig.Equals("Lax", StringComparison.OrdinalIgnoreCase)
                    ? SameSiteMode.Lax
                    : SameSiteMode.None;

            Response.Cookies.Append("asm_jwt", token, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = sameSiteMode,
                Expires = new DateTimeOffset(expiresAt),
                Path = "/"
            });

            return Ok(new LoginResponse
            {
                ExpiraEm = expiresAt,
                UsuarioId = usuario.Id,
                ColaboradorId = usuario.ColaboradorId,
                ColaboradorNome = usuario.NomeColaborador,
                NivelAcesso = usuario.NivelAcesso,
                Permissoes = usuario.Permissoes,
                EhAdministrador = usuario.EhAdministrador
            });
        }

        [HttpPost("logout")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public IActionResult Logout()
        {
            // ETP-24: sair não pausa a tarefa nem muda o limite dela.
            var sameSiteConfig = configuration["Jwt:SameSite"] ?? "None";
            var sameSiteMode = sameSiteConfig.Equals("Strict", StringComparison.OrdinalIgnoreCase)
                ? SameSiteMode.Strict
                : sameSiteConfig.Equals("Lax", StringComparison.OrdinalIgnoreCase)
                    ? SameSiteMode.Lax
                    : SameSiteMode.None;

            Response.Cookies.Delete("asm_jwt", new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = sameSiteMode,
                Path = "/"
            });
            return NoContent();
        }

        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Me()
        {
            var usuarioIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(usuarioIdClaim, out var usuarioId))
                return Unauthorized(new { erro = "Token invalido." });

            var usuario = await Usuario.ObterPorIdAsync(dbContext, usuarioId);
            if (usuario == null || !usuario.Ativo)
                return Unauthorized(new { erro = "Usuario invalido." });

            return Ok(new
            {
                usuarioId = usuario.Id,
                colaboradorId = usuario.ColaboradorId,
                colaboradorNome = usuario.NomeColaborador,
                setorId = usuario.SetorId,
                login = usuario.Login,
                nivelAcesso = usuario.NivelAcesso,
                permissoes = usuario.Permissoes,
                ehAdministrador = usuario.EhAdministrador
            });
        }

        [HttpPut("alterar-senha")]
        [Authorize]
        [EnableRateLimiting("alterar-credenciais")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> AlterarSenha([FromBody] AlterarSenhaRequest request)
        {
            var usuarioIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(usuarioIdClaim, out var usuarioId))
                return Unauthorized(new { erro = "Token invalido." });

            try
            {
                await Usuario.AlterarSenhaAsync(dbContext, usuarioId, request.SenhaAtual, request.NovaSenha);
                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        [HttpPut("alterar-login")]
        [Authorize]
        [EnableRateLimiting("alterar-credenciais")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> AlterarLogin([FromBody] AlterarLoginRequest request)
        {
            var usuarioIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(usuarioIdClaim, out var usuarioId))
                return Unauthorized(new { erro = "Token invalido." });

            try
            {
                await Usuario.AlterarLoginAsync(dbContext, usuarioId, request.NovoLogin);
                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        private static string GerarToken(Usuario usuario, string jwtKey, string jwtIssuer, string jwtAudience, DateTime expiresAtUtc)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new("colaboradorId", usuario.ColaboradorId.ToString()),
                new("colaboradorNome", usuario.NomeColaborador),
                new("nivelAcesso", usuario.NivelAcesso.ToString()),
                new("ehAdministrador", usuario.EhAdministrador.ToString().ToLower()),
                new(ClaimTypes.Name, usuario.Login)
            };

            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: expiresAtUtc,
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
