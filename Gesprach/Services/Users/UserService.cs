using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Dtos.Reponse.User;
using Gesprach.Dtos.Request.User;
using Gesprach.Services.Auth;
using Gesprach.Services.Utility;
using Gesprach.WebSockets.EventHandler;
using Gesprach.WebSockets.WsModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Metadata;
using System.Security.Cryptography;
using System.Text;
using static Gesprach.Common.Enums.FriendEnum;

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
        private readonly RealtimeEventHandler _handler;
        public UserService(GesprachDbContext dbContext,
            TokenService tokenService,
            FileService fileService,
            IpAddressHelper ipAddressHelper,
            FileFormatCheckHelper fileFormatCheckHelper,
            ILogger<AdminService> logger,
            RealtimeEventHandler handler)
        {
            _dbContext = dbContext;
            _tokenService = tokenService;
            _fileService = fileService;
            _ipAddressHelper = ipAddressHelper;
            _fileFormatCheckHelper = fileFormatCheckHelper;
            _logger = logger;
            _handler = handler;
        }

        //預設頭貼圖片
        string preventImage = "SampleAvatar.png";
        string FoldName = "uploads/";

        public async Task<ResponseDataModel<LoginResponse>> Login(string account, string password, UserPlatform platform)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(o => o.Account == account);
            if (user == null)
                return new(ResponseCode.ACCOUNT_NOT_FOUND);

            var response = new LoginResponse();
            var now = DateTimeHelper.PrunedUtcNow();

            // 是否為後台手動凍結
            if (user.IsManuallyDisabled)
                return new(response, ResponseCode.ACCOUNT_BANNED);

            // 鎖定檢查
            if (user.LockoutEnd.HasValue && user.LockoutEnd > now)
                return new(response, ResponseCode.ACCOUNT_BANNED);

            // 自動解鎖
            if (user.LockoutEnd.HasValue && user.LockoutEnd <= now)
            {
                user.LockoutEnd = null;
                user.FailedLoginAttempts = 0;
                user.IsEnabled = true;
                await _dbContext.SaveChangesAsync();
            }

            // 密碼錯誤處理
            if (!VertifyPassword(user.Password, password))
            {
                user.FailedLoginAttempts++;
                response.LoginFailedAttempts = user.FailedLoginAttempts;
                if (user.FailedLoginAttempts >= 5)
                {
                    user.LockoutEnd = now.AddMinutes(20);
                    user.IsEnabled = false;
                }

                await _dbContext.SaveChangesAsync();
                return new(response, ResponseCode.PASSWORD_ERROR);
            }

            // 正確登入
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            user.IsEnabled = true;
            user.LastLoginTime = now;
            user.LastLoginIP = _ipAddressHelper.GetIpAddress();

            var loginGuid = Guid.NewGuid();

            // 設定對應平台的 LoginGuid
            switch (platform)
            {
                case UserPlatform.Web:
                    user.WebLoginGuid = loginGuid;
                    break;
                case UserPlatform.App:
                    user.AppLoginGuid = loginGuid;
                    break;
                default:
                    return new(response, ResponseCode.INVALID_PLATFORM);
            }

            await _dbContext.SaveChangesAsync();

            // 傳 token 含 platform 和對應 GUID
            response.Token = await _tokenService.GenerateUserToken(user, loginGuid, platform);
            return new(response);
        }

        private static bool VertifyPassword(string hashedPassword, string providedPassword)
        {
            var result = _passwordHasher.VerifyHashedPassword(null, hashedPassword, providedPassword);
            return result == PasswordVerificationResult.Success;
        }

        public async Task<ActionResult<ResponseModel>> Register(UserRegisterRequest request)
        {
            if (await _dbContext.Users.AnyAsync(u => u.Account == request.Account))
                return new ResponseModel(ResponseCode.ACCOUNT_EXIST);

            var user = new User
            {
                Avatar = preventImage,
                NickName = request.NickName,
                Account = request.Account,
                Password = HashPassword(request.Password),
                Gender = request.Gender,
                CountryCode = request.CountryCode,
                PhoneNumber = request.PhoneNumber,
                IsEnabled = true,
                IsManuallyDisabled = false,
                FailedLoginAttempts = 0,
                LockoutEnd = null,
                LastLoginTime = null,
                FriendNumber = 0,
                WebLoginGuid = null,
                AppLoginGuid = null
            };

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            return new ResponseModel(ResponseCode.SUCCESS);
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

        /// <summary>
        /// 取得個人資料
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<UserInformationResponse>> GetInformation(int userId)
        {
            User user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            UserInformationResponse response = new()
            {
                userId = user.Id,
                Account = user.Account,
                NickName = user.NickName,
                Avatar = FoldName + user.Avatar,
                FriendNumber = user.FriendNumber,
                Gender = user.Gender,
                CountryCode = user.CountryCode,
                PhoneNumber = user.PhoneNumber,
                IsEnabled = user.IsEnabled
            };

            return new(response);
        }

        /// <summary>
        /// 根據id取得個人資料
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseDataModel<UserBasicInformationResponse>> GetBasicInformation(int userId)
        {
            User user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            UserBasicInformationResponse response = new()
            {
                userId = user.Id,
                Account = user.Account,
                NickName = user.NickName,
                Avatar = FoldName + user.Avatar,
                IsEnabled = user.IsEnabled
            };

            return new(response);
        }

        /// <summary>
        /// 換頭貼
        /// </summary>
        /// <param name="imageUrl"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> ChangeImageUrl(string? imageUrl, int? userId)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            // 如果新圖是有效的且與原圖不同，才進行處理
            if (!string.IsNullOrEmpty(imageUrl) && user.Avatar != imageUrl)
            {
                // 若原圖存在且不是預設圖，則刪除原圖
                if (!string.IsNullOrEmpty(user.Avatar) && user.Avatar != preventImage)
                {
                    _fileService.DeleteAdminFile(user.Avatar);
                }
                // 設定新頭貼
                user.Avatar = imageUrl;
            }

            user.SetLastModified();
            await _dbContext.SaveChangesAsync();

            // 找出好友 ID
            var friendIds = await _dbContext.Friends
                .Where(f => (f.UserIdA == userId || f.UserIdB == userId)
                            && f.FriendStatus == FriendStatus.Friend)
                .Select(f => f.UserIdA == userId ? f.UserIdB : f.UserIdA)
                .ToListAsync();

            // 建立一筆全域的 ContactHistory
            var history = new ConactHistory
            {
                UserId = user.Id, // 更新者本人
                TargetUserId = null, // 全域事件，不針對單一好友
                Action = FriendHistoryAction.Friend_Updated,
            };

            _dbContext.ConactHistories.Add(history);

            await _dbContext.SaveChangesAsync();

            // 呼叫 WS
            if (friendIds.Any())
            {
                await _handler.FriendInfoUpdatedAsync(new FriendInfoUpdatedEvent
                {
                    TargetUserIds = friendIds,
                    UserId = user.Id,
                    Avatar = FoldName + user.Avatar,
                    Nickname = user.NickName,
                    UpdateTime = DateTimeHelper.PrunedUtcNow()
                });
            }

            return new ResponseModel(ResponseCode.SUCCESS);
        }

        /// <summary>
        /// 換暱稱
        /// </summary>
        /// <param name="nickname"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> ChangeNickName(string? nickname, int? userId)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            user.NickName = nickname;
            user.SetLastModified();
            await _dbContext.SaveChangesAsync();

            // 找出好友 ID
            var friendIds = await _dbContext.Friends
                .Where(f => (f.UserIdA == userId || f.UserIdB == userId)
                            && f.FriendStatus == FriendStatus.Friend)
                .Select(f => f.UserIdA == userId ? f.UserIdB : f.UserIdA)
                .ToListAsync();

            // 建立一筆全域的 ContactHistory
            var history = new ConactHistory
            {
                UserId = user.Id, // 更新者本人
                TargetUserId = null, // 全域事件，不針對單一好友
                Action = FriendHistoryAction.Friend_Updated,
            };

            _dbContext.ConactHistories.Add(history);

            await _dbContext.SaveChangesAsync();

            // 呼叫 WS
            if (friendIds.Any())
            {
                await _handler.FriendInfoUpdatedAsync(new FriendInfoUpdatedEvent
                {
                    TargetUserIds = friendIds,
                    UserId = user.Id,
                    Avatar = FoldName + user.Avatar,
                    Nickname = user.NickName,
                    UpdateTime = DateTimeHelper.PrunedUtcNow()
                });
            }

            return new ResponseModel(ResponseCode.SUCCESS);
        }

        /// <summary>
        /// 刪除帳號
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> Delete(int userId, string password)
        {
            User user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            var passwordHasher = new PasswordHasher<User>();
            var verifyResult = passwordHasher.VerifyHashedPassword(user, user.Password, password);

            if (verifyResult == PasswordVerificationResult.Failed)
            {
                return new(ResponseCode.PASSWORD_ERROR, "密碼錯誤");
            }

            user.IsEnabled = false;
            user.IsManuallyDisabled = true;

            await _dbContext.SaveChangesAsync();
            return new(ResponseCode.SUCCESS);
        }

        public async Task<ResponseModel> Logout(int userId, Guid userGuid, UserPlatform platform)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
                return new(ResponseCode.ACCOUNT_NOT_FOUND);

            switch (platform)
            {
                case UserPlatform.Web:
                    if (user.WebLoginGuid == userGuid)
                        user.WebLoginGuid = null;
                    break;
                case UserPlatform.App:
                    if (user.AppLoginGuid == userGuid)
                        user.AppLoginGuid = null;
                    break;
                default:
                    return new(ResponseCode.INVALID_PLATFORM);
            }

            await _dbContext.SaveChangesAsync();
            return new(ResponseCode.SUCCESS);
        }

        public async Task<ResponseDataModel<List<BlacklistUserResponse>>> GetBlacklist(int userId)
        {
            var blacklists = await _dbContext.Blacklists
                .Where(b => b.UserId == userId)
                .Include(b => b.BlackUser)
                .ToListAsync();

            var result = blacklists.Select(b => new BlacklistUserResponse
            {
                UserId = b.BlackUserId,
                NickName = b.BlackUser.NickName,
                Avatar = FoldName + b.BlackUser.Avatar
            }).ToList();

            return new(result);
        }

        public async Task<ActionResult<ResponseModel>> UserProblem(UserProblemRequest request)
        {
            var userProblem = new UserProblem
            {
                ProblemImage1 = request.ProblemImage1,
                ProblemImage2 = request.ProblemImage2,
                ProblemImage3 = request.ProblemImage3,
                ProblemDescribe = request.ProblemDescribe,
                Contact = request.Contact
            };

            _dbContext.UserProblems.Add(userProblem);
            await _dbContext.SaveChangesAsync();

            return new ResponseModel(ResponseCode.SUCCESS);
        }
    }
}
