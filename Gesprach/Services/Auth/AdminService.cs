using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.GoogleOtp;
using Gesprach.Services.Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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
        string preventImage = "SampleAvatar.png";
        string FoldName = "uploads/";
        public async Task<ResponseDataModel<LoginResponse>> Login(string account, string password, HttpContext httpContext, string? otpAuthCode = null, string? loginAddress = null)
        {
            Admin admin = await _dbContext.Admins.FirstOrDefaultAsync(x => x.Account == account);
            if (admin == null)
            {
                return new(ResponseCode.ACCOUNT_NOT_FOUND);
            }

            LoginResponse response = new LoginResponse();

            if (!admin.IsEnabled)
            {
                if (admin.FailedLoginAttempts == 5)
                {
                    response.LoginFailedAttempts = admin.FailedLoginAttempts;
                    return new(response, ResponseCode.ACCOUNT_BANNED);
                }
                return new(ResponseCode.ACCOUNT_BANNED);
            }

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

            // Google Authenticator 驗證碼驗證
            if (admin.IsGoogleAuthEnabled)
            {
                if (string.IsNullOrEmpty(otpAuthCode))
                {
                    return new(ResponseCode.OTP_REQUIRED, "需要提供驗證碼");
                }

                bool otpValid = GoogleOtpHelper.VerifyOtpCode(admin.GoogleAuthKey, otpAuthCode);
                if (!otpValid)
                {
                    return new(ResponseCode.OTP_INVALID, "驗證碼錯誤");
                }
            }

            string ip = httpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString();
            admin.LastLoginIp = ip;
            admin.LastLoginAddress = loginAddress;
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

        /// <summary>
        /// 取得個人資料
        /// </summary>
        /// <param name="adminId"></param>
        /// <param name="httpContext"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<InformationResponse>> GetInformation(int adminId, HttpContext httpContext)
        {
            Admin admin = await _dbContext.Admins.FindAsync(adminId);
            if (admin == null)
            {
                return new(ResponseCode.ADMIN_NOT_FOUND);
            }

            Role role = await _dbContext.Roles.FirstOrDefaultAsync(x => x.Id == admin.RoleId);

            string ip = httpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "Unknown"; 

            InformationResponse response = new()
            {
                Account = admin.Account,
                NickName = admin.NickName,
                ImageUrl = FoldName + admin.ImageUrl,
                RoleName = role?.Name,
                Permissions = await _dbContext.RolePermissions
                    .AsNoTracking()
                    .Where(x => x.RoleId == admin.RoleId)
                    .Select(x => x.Permission.Name)
                    .ToListAsync(),
                IpAddress = ip,
                IsGoogleAuthEnabled = admin.IsGoogleAuthEnabled,
                Location = admin.LastLoginAddress
            };

            return new(response);
        }

        public async Task<ResponseDataModel<FailedAttemptResponse>> ChangePassword(int adminId, string oldPassword, string newPassword, string passwordConfirm)
        {
            var admin = await _dbContext.Admins.FindAsync(adminId);
            if (admin == null)
            {
                return new(ResponseCode.ADMIN_NOT_FOUND);
            }

            var response = new FailedAttemptResponse();

            if (!VertifyPassword(admin.Password, oldPassword))
            {
                admin.FailedLoginAttempts += 1;
                response.FailedAttempts = admin.FailedLoginAttempts;
                if (admin.FailedLoginAttempts == 5)
                {
                    admin.IsEnabled = false;
                    await _dbContext.SaveChangesAsync();
                    return new(response, ResponseCode.ACCOUNT_BANNED);
                }

                await _dbContext.SaveChangesAsync();
                return new(response, ResponseCode.PASSWORD_ERROR);
            }

            if (!string.Equals(newPassword, passwordConfirm))
            {
                return new(ResponseCode.PASSWORD_NOT_MATCH);
            }

            // 🚫 檢查新密碼是否與帳號相同
            if (newPassword.Equals(admin.Account, StringComparison.OrdinalIgnoreCase))
            {
                return new(ResponseCode.PASSWORD_TOO_SIMPLE, "密碼為白癡組合或與帳號相同");
            }

            // 🚫 檢查新密碼是否為常見弱密碼
            var weakPasswords = new HashSet<string> { "111111", "123456", "123123", "654321" };
            if (weakPasswords.Contains(newPassword))
            {
                return new(ResponseCode.PASSWORD_TOO_SIMPLE, "密碼為白癡組合或與帳號相同");
            }

            // ✅ 通過驗證，儲存新密碼
            admin.FailedLoginAttempts = 0;
            admin.Password = HashPassword(newPassword);
            admin.SetLastModified();
            await _dbContext.SaveChangesAsync();

            return new(ResponseCode.SUCCESS);
        }

        public async Task<ResponseModel> ChangeImageUrl(string? imageUrl, int? adminId)
        {
            var admin = await _dbContext.Admins.FindAsync(adminId);
            if (admin == null)
            {
                return new(ResponseCode.ADMIN_NOT_FOUND);
            }

            //刪除舊頭貼
            if (admin.ImageUrl != imageUrl && imageUrl != preventImage && admin.ImageUrl != null)
            {
                _fileService.DeleteAdminFile(admin.ImageUrl);
            }
            admin.ImageUrl = imageUrl;
            admin.SetLastModified();
            await _dbContext.SaveChangesAsync();

            return new ResponseModel(ResponseCode.SUCCESS);
        }

        public async Task<ResponsePagingDataModel<AdminPageItemResponse>> GetPageList(
            string? keyword,
            bool? isEnabled,
            DateTime? createDateStartRange,
            DateTime? createDateEndRange,
            int pageIndex,
            int pageSize)
        {
            IQueryable<AdminPageItemResponse> query = _dbContext.Admins
                .Select(a => new AdminPageItemResponse
                {
                    Id = a.Id,
                    Account = a.Account,
                    NickName = a.NickName,
                    Role = a.Role.Name,
                    Create = a.Create,
                    LastLoginTime = a.LastLoggingTime,
                    LastLoginIp = a.LastLoginIp,
                    IsEnabled = a.IsEnabled
                });

            // 關鍵字查詢
            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(x => x.Account.Contains(keyword) || x.NickName.Contains(keyword));
            }

            // 是否啟用
            if (isEnabled.HasValue)
            {
                query = query.Where(x => x.IsEnabled == isEnabled.Value);
            }

            // 建立日期範圍
            if (createDateStartRange != null && createDateEndRange != null)
            {
                query = query.Where(x => x.Create >= createDateStartRange && x.Create <= createDateEndRange);
            }

            // 總筆數
            int count = await query.CountAsync();

            // 分頁
            var skip = (pageIndex - 1) * pageSize;

            List<AdminPageItemResponse> pageData = await query
                .AsNoTracking()
                .OrderByDescending(x => x.Id)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync();

            return new(count, pageData);
        }


        public async Task<ResponseModel> Add(string? imageUrl,string nickName,
            string account,string password,string passwordConfirm,int roleId,
            bool? isEnable,string? remark,HttpContext httpContext)
        {
            if (await _dbContext.Admins.AnyAsync(x => x.Account == account))
            {
                return new(ResponseCode.ACCOUNT_EXIST);
            }

            if (!string.Equals(password, passwordConfirm))
            {
                return new(ResponseCode.PASSWORD_NOT_MATCH);
            }

            if (!await _dbContext.Roles.AnyAsync(x => x.Id == roleId))
            {
                return new(ResponseCode.ROLE_NOT_FOUND);
            }

            // 檢查密碼強度
            if (string.Equals(password, account, StringComparison.OrdinalIgnoreCase))
            {
                return new(ResponseCode.PASSWORD_TOO_SIMPLE, "密碼為白癡組合或與帳號相同"); // 密碼不能與帳號相同
            }

            string[] weakPasswords = new[] { "111111", "123456", "123123", "654321" };
            if (weakPasswords.Contains(password))
            {
                return new(ResponseCode.PASSWORD_TOO_SIMPLE, "密碼為白癡組合或與帳號相同"); // 密碼過於簡單
            }

            Admin admin = new()
            {
                ImageUrl = imageUrl ?? preventImage,
                Account = account,
                Password = HashPassword(password),
                NickName = nickName,
                RoleId = roleId,
                IsEnabled = isEnable ?? true,
                Remark = remark
            };

            await _dbContext.Admins.AddAsync(admin);
            await _dbContext.SaveChangesAsync();

            return new(ResponseCode.SUCCESS);
        }

        public async Task<ResponseDataModel<AdminDetailResponse>> Get(int id)
        {
            var adminDetailResponse = await _dbContext.Admins
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new AdminDetailResponse
                {
                    ImageUrl = FoldName + x.ImageUrl,
                    Id = x.Id,
                    Account = x.Account,
                    NickName = x.NickName,
                    RoleId = x.RoleId,
                    IsEnabled = x.IsEnabled,
                    Remark = x.Remark,
                })
                .FirstOrDefaultAsync();

            if (adminDetailResponse == null)
            {
                return new(ResponseCode.ADMIN_NOT_FOUND);
            }

            return new(adminDetailResponse);
        }

        public async Task<ResponseDataModel<List<RoleItemResponse>>> GetRoleList()
        {
            List<RoleItemResponse> roleList = await _dbContext.Roles
                .AsNoTracking()
                .Select(x => new RoleItemResponse
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToListAsync();

            return new(roleList);
        }

        public async Task<ResponseModel> Update(string? imageUrl, int adminId, string nickName, string? password, string? passwordConfirm, int roleId, bool? isEnabled, string? remark)
        {
            Admin admin = await _dbContext.Admins.FindAsync(adminId);
            if (admin == null)
            {
                return new(ResponseCode.ADMIN_NOT_FOUND);
            }

            // 不可異動系統管理員
            if (admin.Id == 1)
            {
                return new(ResponseCode.ADMINISTRATOR_CANNOT_EDIT);
            }

            // 檢查密碼是否相同
            if (!string.IsNullOrEmpty(password))
            {
                if (string.Equals(password, passwordConfirm))
                {
                    admin.Password = HashPassword(password);
                }
                else
                {
                    return new(ResponseCode.PASSWORD_NOT_MATCH);
                }
            }

            // 檢查角色是否存在
            if (!await _dbContext.Roles.AnyAsync(x => x.Id == roleId))
            {
                return new(ResponseCode.ROLE_NOT_FOUND);
            }

            // 頭貼處理（避免刪除預設圖，空圖不更新）
            if (!string.IsNullOrEmpty(imageUrl) && admin.ImageUrl != imageUrl)
            {
                // 刪除舊圖（前提是舊圖存在且不是預設圖）
                if (!string.IsNullOrEmpty(admin.ImageUrl) && admin.ImageUrl != preventImage)
                {
                    _fileService.DeleteAdminFile(admin.ImageUrl);
                }

                // 設定新圖
                admin.ImageUrl = imageUrl;
            }

            admin.NickName = nickName;
            admin.RoleId = roleId;
            if (isEnabled.HasValue)
            {
                admin.IsEnabled = isEnabled.Value;
            }
            admin.SetLastModified();
            admin.Remark = remark;
            await _dbContext.SaveChangesAsync();

            return new(ResponseCode.SUCCESS);
        }

        public async Task<ResponseModel> Toggle(int id, bool isEnabled)
        {
            Admin admin = await _dbContext.Admins.FindAsync(id);
            if (admin == null)
            {
                return new(ResponseCode.ADMIN_NOT_FOUND);
            }

            if (isEnabled)
            {
                admin.FailedLoginAttempts = 0;
            }
            else
            {
                // 不可停用系統管理員
                if (admin.Id == 1)
                {
                    return new(ResponseCode.ADMINISTRATOR_CANNOT_EDIT);
                }
            }

            admin.IsEnabled = isEnabled;
            admin.SetLastModified();
            await _dbContext.SaveChangesAsync();
            return new(ResponseCode.SUCCESS);
        }

        /// <summary>
        /// PKBDF2 密碼雜湊加密
        /// </summary>
        /// <param name="password">原始密碼</param>
        /// <returns></returns>
        private static string HashPassword(string password)
        {
            return _passwordHasher.HashPassword(null, password);
        }

        public async Task<(string qrCodeSvg, string secret)> GenerateGoogleSecretAsync(int adminId)
        {
            var admin = await _dbContext.Admins.FirstOrDefaultAsync(a => a.Id == adminId)
                ?? throw new UnauthorizedAccessException("找不到管理員");

            var secret = GoogleOtpHelper.GenerateSecretKey();
            admin.GoogleAuthKey = secret;
            admin.IsGoogleAuthEnabled = false;

            await _dbContext.SaveChangesAsync();

            string issuer = "Gesprach";
            string qrCodeSvg = GoogleOtpHelper.GenerateQrCodeSvgBase64(secret, admin.Account, issuer);

            return (qrCodeSvg, secret);
        }

        public async Task<bool> BindGoogleAuthAsync(int adminId, string code)
        {
            var admin = await _dbContext.Admins.FirstOrDefaultAsync(a => a.Id == adminId)
                ?? throw new UnauthorizedAccessException("找不到管理員");

            if (string.IsNullOrEmpty(admin.GoogleAuthKey))
                throw new InvalidOperationException("尚未產生 Google 驗證密鑰");

            bool isValid = GoogleOtpHelper.VerifyOtpCode(admin.GoogleAuthKey, code);
            if (!isValid)
                return false;

            admin.IsGoogleAuthEnabled = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteGoogleAuthAsync(int adminId, string code)
        {
            var admin = await _dbContext.Admins.FirstOrDefaultAsync(a => a.Id == adminId)
                ?? throw new UnauthorizedAccessException("找不到管理員");

            if (string.IsNullOrEmpty(admin.GoogleAuthKey) || !admin.IsGoogleAuthEnabled)
                throw new InvalidOperationException("尚未綁定 Google Auth");

            bool isValid = GoogleOtpHelper.VerifyOtpCode(admin.GoogleAuthKey, code);
            if (!isValid)
                return false;

            admin.GoogleAuthKey = null;
            admin.IsGoogleAuthEnabled = false;
            await _dbContext.SaveChangesAsync();
            return true;
        }

    }
}
