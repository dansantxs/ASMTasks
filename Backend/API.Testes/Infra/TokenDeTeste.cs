using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace API.Testes.Infra
{
    /// <summary>
    /// Token JWT com as mesmas claims do login (AuthController.GerarToken), assinado com a chave de
    /// teste (ADR 0002, item 5).
    /// </summary>
    public static class TokenDeTeste
    {
        public static string Gerar(int usuarioId, int colaboradorId, string colaboradorNome, bool ehAdministrador,
            string login, int nivelAcesso = 0, DateTime? expiraEmUtc = null)
        {
            var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ConfiguracaoDeTeste.ChaveJwt));
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuarioId.ToString()),
                new("colaboradorId", colaboradorId.ToString()),
                new("colaboradorNome", colaboradorNome),
                new("nivelAcesso", nivelAcesso.ToString()),
                new("ehAdministrador", ehAdministrador.ToString().ToLower()),
                new(ClaimTypes.Name, login)
            };
            var token = new JwtSecurityToken(
                issuer: ConfiguracaoDeTeste.EmissorJwt,
                audience: ConfiguracaoDeTeste.AudienciaJwt,
                claims: claims,
                expires: expiraEmUtc ?? DateTime.UtcNow.AddHours(1),
                signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        /// <summary>Parâmetros de validação iguais aos do Program.cs, para conferir o token sem subir a API.</summary>
        public static TokenValidationParameters ParametrosDaApi() => new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = ConfiguracaoDeTeste.EmissorJwt,
            ValidAudience = ConfiguracaoDeTeste.AudienciaJwt,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ConfiguracaoDeTeste.ChaveJwt)),
            ClockSkew = TimeSpan.Zero
        };
    }
}
