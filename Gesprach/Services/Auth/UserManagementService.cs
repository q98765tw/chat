using Gesprach.Common.Enums;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Dtos.Reponse.User;
using Gesprach.Dtos.Request.Auth;
using Gesprach.Dtos.Request.User;
using Gesprach.Services.Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gesprach.Services.Auth
{
    public class UserManagementService
    {
        private readonly GesprachDbContext _dbContext;
        private readonly ILogger<UserManagementService> _logger;
        private readonly TokenService _tokenService;
        private readonly FileService _fileService;
        private static readonly PasswordHasher<Admin> _passwordHasher = new PasswordHasher<Admin>();

        public UserManagementService(
            GesprachDbContext dbContext,
            ILogger<UserManagementService> logger,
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

        public async Task<ResponsePagingDataModel<UserPageItemResponse>> GetPageList(
            string? keyword,
            bool? isEnabled,
            DateTime? createDateStartRange,
            DateTime? createDateEndRange,
            int pageIndex,
            int pageSize)
        {
            IQueryable<UserPageItemResponse> query = _dbContext.Users
                .Select(a => new UserPageItemResponse
                {
                    Id = a.Id,
                    Account = a.Account,
                    NickName = a.NickName,
                    FriendNumber = a.FriendNumber,
                    Gender = a.Gender,
                    CountryCode = a.CountryCode,
                    PhoneNumber = a.PhoneNumber,
                    Create = a.Create,
                    LastModified = a.LastModified,
                    IsEnabled = a.IsEnabled
                });

            // 關鍵字搜尋
            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(x => x.Account.Contains(keyword) || x.NickName.Contains(keyword));
            }

            // 啟用狀態篩選
            if (isEnabled.HasValue)
            {
                query = query.Where(x => x.IsEnabled == isEnabled.Value);
            }

            // 建立時間區間
            if (createDateStartRange != null && createDateEndRange != null)
            {
                query = query.Where(x => x.Create >= createDateStartRange && x.Create <= createDateEndRange);
            }

            int count = await query.CountAsync();

            var skip = (pageIndex - 1) * pageSize;

            List<UserPageItemResponse> pageData = await query
                .AsNoTracking()
                .OrderByDescending(x => x.Id)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync();

            return new(count, pageData);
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
                Account = user.Account,
                NickName = user.NickName,
                Avatar = FoldName + user.Avatar,
                FriendNumber = user.FriendNumber,
                Gender = user.Gender,
                CountryCode = user.CountryCode,
                PhoneNumber = user.PhoneNumber,
                Note = user.Note,
                IsEnabled = user.IsEnabled
            };

            return new(response);
        }

        public async Task<ActionResult<ResponseModel>> Add(UserRegisterRequest request)
        {
            if (await _dbContext.Users.AnyAsync(u => u.Account == request.Account))
                return new ResponseModel(ResponseCode.ACCOUNT_EXIST);

            var user = new User
            {
                Avatar = request.Avatar?? preventImage,
                NickName = request.NickName,
                Account = request.Account,
                Password = HashPassword(request.Password),
                Gender = request.Gender,
                CountryCode = request.CountryCode,
                PhoneNumber = request.PhoneNumber,
                Note = request.Note,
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

        public async Task<ResponseModel> Update(UpdateUserRequest request)
        {
            User user = await _dbContext.Users.FindAsync(request.Id);
            if (user == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            // 檢查密碼是否相同
            if (!string.IsNullOrEmpty(request.Password))
            {
                if (string.Equals(request.Password, request.ConfirmPassword))
                {
                    user.Password = HashPassword(request.Password);
                }
                else
                {
                    return new(ResponseCode.PASSWORD_NOT_MATCH);
                }
            }

            //刪除舊頭貼
            if (request.Avatar != null && user.Avatar != request.Avatar && request.Avatar != preventImage && user.Avatar != null)
            {
                _fileService.DeleteAdminFile(user.Avatar);
                user.Avatar = request.Avatar;
            }

            user.NickName = request.NickName;
            user.SetLastModified();
            user.Gender = request.Gender;
            user.CountryCode = request.CountryCode;
            user.PhoneNumber = request.PhoneNumber;
            user.Note = request.Note;
            await _dbContext.SaveChangesAsync();

            return new(ResponseCode.SUCCESS);
        }

        public async Task<ResponseModel> Freeze(int userId)
        {
            User user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }
            
            user.IsEnabled = !user.IsEnabled;
            user.IsManuallyDisabled = !user.IsManuallyDisabled;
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
    }
}
