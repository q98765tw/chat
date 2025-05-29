using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Services.Auth;
using Gesprach.Services.Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Gesprach.Services.Users
{
    public class UserService
    {
        private readonly GesprachDbContext _dbContext;
        private readonly ILogger<AdminService> _logger;
        private readonly TokenService _tokenService;
        private readonly FileService _fileService;
        private static readonly PasswordHasher<User> _passwordHasher = new PasswordHasher<User>();
        private readonly IpAddressHelper _ipAddressHelper;
        private readonly FileFormatCheckHelper _fileFormatCheckHelper;
        public UserService(GesprachDbContext dbContext,
            TokenService tokenService,
            FileService fileService,
            IpAddressHelper ipAddressHelper,
            FileFormatCheckHelper fileFormatCheckHelper,
            ILogger<AdminService> logger)
        {
            _dbContext = dbContext;
            _tokenService = tokenService;
            _fileService = fileService;
            _ipAddressHelper = ipAddressHelper;
            _fileFormatCheckHelper = fileFormatCheckHelper;
            _logger = logger;
        }

        public async Task<ResponseDataModel<LoginResponse>> Login(string account, string password)
        {
            User user = await _dbContext.Users.FirstOrDefaultAsync(o => o.Account == account);
            if (user == null)
            {
                return new(ResponseCode.ACCOUNT_NOT_FOUND);
            }

            LoginResponse response = new LoginResponse();

            var now = DateTimeHelper.PrunedUtcNow();

            // 檢查帳號是否在鎖定狀態
            if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > now)
            {
                response.LoginFailedAttempts = user.FailedLoginAttempts;
                return new(response, ResponseCode.ACCOUNT_BANNED);
            }

            // 若鎖定時間已過，自動解除鎖定與啟用
            if (user.LockoutEnd.HasValue && user.LockoutEnd.Value <= now)
            {
                user.LockoutEnd = null;
                user.FailedLoginAttempts = 0;
                user.IsEnabled = true;
                await _dbContext.SaveChangesAsync();
            }

            // 檢查密碼
            if (!VertifyPassword(user.Password, password))
            {
                user.FailedLoginAttempts += 1;
                response.LoginFailedAttempts = user.FailedLoginAttempts;

                if (user.FailedLoginAttempts >= 5)
                {
                    user.LockoutEnd = now.AddMinutes(20);
                    user.IsEnabled = false;
                }

                await _dbContext.SaveChangesAsync();
                return new(response, ResponseCode.PASSWORD_ERROR);
            }

            // 成功登入：重置錯誤與鎖定狀態
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            user.IsEnabled = true;
            user.LastLoginTime = now;
            user.LastLoginIP = _ipAddressHelper.GetIpAddress();
            user.LoginGuid = Guid.NewGuid();

            await _dbContext.SaveChangesAsync();
            response.Token = await _tokenService.GenerateUserToken(user, user.LoginGuid.Value);

            return new(response);
        }

        private static bool VertifyPassword(string hashedPassword, string providedPassword)
        {
            var result = _passwordHasher.VerifyHashedPassword(null, hashedPassword, providedPassword);
            return result == PasswordVerificationResult.Success;
        }
    }
}
