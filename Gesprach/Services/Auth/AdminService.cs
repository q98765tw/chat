using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Services.Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Gesprach.Services.Auth
{
    public class AdminService
    {
        private readonly GesprachDbContext _dbContext;
        private readonly ILogger<AdminService> _logger;
        private readonly TokenService _tokenService;
        private readonly FileService _fileService;
        private static readonly PasswordHasher<Admin> _passwordHasher = new PasswordHasher<Admin>();

        public AdminService(
            GesprachDbContext dbContext,
            ILogger<AdminService> logger,
            TokenService tokenService,
            FileService fileService)
        {
            _dbContext = dbContext;
            _logger = logger;
            _tokenService = tokenService;
            _fileService = fileService;
        }

        //預設頭貼圖片
        string preventImage = "ae90a728-a4fd-4973-ab43-c965a8927924.jpg";
        string FoldName = "uploads/";
        public async Task<ResponseDataModel<LoginResponse>> Login(string account, string password, HttpContext httpContext)
        {
            Admin admin = await _dbContext.Admins.FirstOrDefaultAsync(x => x.Account == account);
            if (admin == null)
            {
                return new(ResponseCode.ACCOUNT_NOT_FOUND);
            }

            LoginResponse response = new LoginResponse();

            if (!admin.IsEnabled)
            {
                // 5次登入失敗 --> 帳號被停用
                if (admin.FailedLoginAttempts == 5)
                {
                    response.LoginFailedAttempts = admin.FailedLoginAttempts;
                    return new(response, ResponseCode.ACCOUNT_BANNED);
                }

                // Other 原因 --> 帳號被後台停用
                return new(ResponseCode.ACCOUNT_BANNED);
            }

            // 密碼錯誤
            if (!VertifyPassword(admin.Password, password))
            {
                admin.FailedLoginAttempts += 1;
                response.LoginFailedAttempts = admin.FailedLoginAttempts;
                if (admin.FailedLoginAttempts == 5)
                {
                    admin.IsEnabled = false;
                    await _dbContext.SaveChangesAsync();
                    return new(response, ResponseCode.ACCOUNT_BANNED);
                }
                await _dbContext.SaveChangesAsync();
                return new(response, ResponseCode.PASSWORD_ERROR);
            }
            string ip = httpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString();
            admin.LastLoginIp = ip;
            admin.FailedLoginAttempts = 0;
            admin.SetLastModified();
            admin.LastLoggingTime = admin.LastModified;
            admin.AdminGuid = Guid.NewGuid();
            await _dbContext.SaveChangesAsync();

            var token = await _tokenService.GenerateAdminToken(admin);
            response.Token = token;
            return new(response);
        }

        /// <summary>
        /// 驗證密碼
        /// </summary>
        /// <param name="hashedPassword">雜湊後的加密密碼</param>
        /// <param name="providedPassword">想驗證的原始密碼</param>
        /// <returns></returns>
        private static bool VertifyPassword(string hashedPassword, string providedPassword)
        {
            var result = _passwordHasher.VerifyHashedPassword(null, hashedPassword, providedPassword);
            return result == PasswordVerificationResult.Success;
        }
    }
}
