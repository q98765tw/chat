using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using System.Net.Mime;
using System.Security.Claims;
using System.Text;

namespace Gesprach.Confrigurations
{
    public static class ConfigureAuthService
    {
        public static IServiceCollection AddAuthService(this IServiceCollection services, IConfiguration configuration)
        {
            // 驗證
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    // Save Token in HttpContext ==> 後台後續驗證 Token
                    SaveSigninToken = true,

                    // 驗證 JWT 有效期間
                    ValidateLifetime = true,
                    // 時間偏移量（不允許誤差時間）
                    ClockSkew = TimeSpan.Zero,
                    // Token 必須包含 有效期間 exp
                    RequireExpirationTime = true,

                    // 驗證 JWT 發行者、接收者
                    ValidateIssuer = true,
                    ValidIssuer = configuration.GetValue<string>("Jwt:Issuer"),
                    ValidateAudience = true,
                    ValidAudience = configuration.GetValue<string>("Jwt:Audience"),

                    // 驗證 JWT 簽章金鑰
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration.GetValue<string>("Jwt:Secret"))),

                    // 角色聲明
                    RoleClaimType = AuthConstants.Claim.Role
                };

                options.Events = new JwtBearerEvents
                {
                    // Token 驗證成功
                    OnTokenValidated = async context =>
                    {
                        var dbContext = context.HttpContext.RequestServices.GetRequiredService<GesprachDbContext>();
                        var claimsIdentity = (ClaimsIdentity)context.Principal.Identity;

                        // 取得角色權限
                        if (int.TryParse(context.Principal.FindFirstValue(AuthConstants.Claim.RoleId), out int roleId))
                        {
                            var permissions = await dbContext.RolePermissions
                                .Where(rp => rp.RoleId == roleId)
                                .Select(rp => rp.Permission.Name)
                                .ToListAsync();
                            claimsIdentity?.AddClaims(permissions.Select(permission => new Claim("Permission", permission)));
                        }
                    },
                    // Token 驗證失敗
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        context.Response.ContentType = MediaTypeNames.Application.Json;

                        ResponseModel responseModel;

                        // 判斷 未登入、Token 過期、Token 無效
                        responseModel = context.AuthenticateFailure switch
                        {
                            null => new ResponseModel(ResponseCode.NO_LOGIN),
                            SecurityTokenExpiredException => new ResponseModel(ResponseCode.NO_LOGIN),
                            _ => new ResponseModel(ResponseCode.TOKEN_INVALID)
                        };

                        return context.Response.WriteAsync(JsonConvert.SerializeObject(responseModel));
                    },
                    // 驗證成功 but 權限不足
                    OnForbidden = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        context.Response.ContentType = MediaTypeNames.Application.Json;

                        var responseModel = new ResponseModel(ResponseCode.FORBID);
                        return context.Response.WriteAsync(JsonConvert.SerializeObject(responseModel));
                    }
                };

                // 生產環境時應關閉
                options.IncludeErrorDetails = true;
            });

            // 授權聲明
            services.AddAuthorization(options =>
            {
                options.AddPolicy(AuthConstants.Permission.ViewRole, policy =>
                    policy.RequireClaim(AuthConstants.Claim.Permission, AuthConstants.Permission.ViewRole));

                options.AddPolicy(AuthConstants.Permission.EditRole, policy =>
                    policy.RequireClaim(AuthConstants.Claim.Permission, AuthConstants.Permission.EditRole));

                options.AddPolicy(AuthConstants.Permission.EditAdminAccount, policy =>
                    policy.RequireClaim(AuthConstants.Claim.Permission, AuthConstants.Permission.EditAdminAccount));

                options.AddPolicy(AuthConstants.Permission.ViewAdminAccount, policy =>
                    policy.RequireClaim(AuthConstants.Claim.Permission, AuthConstants.Permission.ViewAdminAccount));

                options.AddPolicy(AuthConstants.Permission.ThawAdminAccount, policy =>
                    policy.RequireClaim(AuthConstants.Claim.Permission, AuthConstants.Permission.ThawAdminAccount));

                options.AddPolicy(AuthConstants.Permission.ViewUserAccount, policy =>
                    policy.RequireClaim(AuthConstants.Claim.Permission, AuthConstants.Permission.ViewUserAccount));

                options.AddPolicy(AuthConstants.Permission.EditUserAccount, policy =>
                    policy.RequireClaim(AuthConstants.Claim.Permission, AuthConstants.Permission.EditUserAccount));

                options.AddPolicy(AuthConstants.Permission.ThawUserAccount, policy =>
                    policy.RequireClaim(AuthConstants.Claim.Permission, AuthConstants.Permission.ThawUserAccount));
            });

            return services;
        }
    }
}
