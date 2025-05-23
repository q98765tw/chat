using Gesprach.Common;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Gesprach.Services.Utility
{
    public class TokenService
    {
        private readonly GesprachDbContext _dbContext;
        private readonly ILogger<TokenService> _logger;
        private readonly byte[] _key;
        private readonly string _issuer;
        private readonly string _audience;

        public TokenService(
            GesprachDbContext dbContext,
            ILogger<TokenService> logger,
            IConfiguration configuration)
        {
            _dbContext = dbContext;
            _logger = logger;
            _key = Encoding.ASCII.GetBytes(configuration["Jwt:Secret"]);
            _issuer = configuration["Jwt:Issuer"];
            _audience = configuration["Jwt:Audience"];
        }

        public async Task<string> GenerateAdminToken(Admin admin)
        {
            string databaseTime = (await _dbContext.Roles.Where(x => x.Id == admin.RoleId).Select(x => x.LastModified).FirstOrDefaultAsync())?.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture) ?? "";

            var claims = new List<Claim>
            {
                new Claim(AuthConstants.Claim.AdminId, admin.Id.ToString()),
                new Claim(AuthConstants.Claim.RoleId, admin.RoleId.ToString()),
                new Claim(AuthConstants.Claim.RoleModifiedTime, databaseTime),
                new Claim(AuthConstants.Claim.AdminGuid, admin.AdminGuid.ToString()??"")
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTimeHelper.PrunedUtcNow().AddHours(6),
                Issuer = _issuer,
                Audience = _audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(_key), SecurityAlgorithms.HmacSha256Signature)
            };

            SecurityToken token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public async Task<string> GenerateUserToken(User user, Guid guid)
        {
            var claims = new List<Claim>
            {
                new Claim(AuthConstants.Claim.UserId, user.Id.ToString()),
                new Claim(AuthConstants.Claim.CustomerId, user.CustomerID.ToString()),
                new Claim(AuthConstants.Claim.DeptId, user.DeptID.ToString()),
                new Claim(AuthConstants.Claim.UserGuid, guid.ToString()),
            };
            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTimeHelper.PrunedUtcNow().AddHours(6),
                Issuer = _issuer,
                Audience = _audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(_key), SecurityAlgorithms.HmacSha256Signature)
            };

            SecurityToken token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
