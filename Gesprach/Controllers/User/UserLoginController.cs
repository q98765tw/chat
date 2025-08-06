using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Controllers.Base;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Dtos.Reponse.User;
using Gesprach.Dtos.Request.User;
using Gesprach.Services;
using Gesprach.Services.Auth;
using Gesprach.Services.Users;
using Gesprach.Services.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Net.Mime;

namespace Gesprach.Controllers.User
{
    [Tags("APP-登入/註冊/個人")]
    [Route("api/user")]
    [ApiExplorerSettings(GroupName = SwaggerConst.APP)]
    [Produces(MediaTypeNames.Application.Json)]
    [Authorize]
    [ApiController]
    public class UserLoginController : WebController
    {
        private readonly UserService _userService;
        private readonly TokenService _tokenService;
        public UserLoginController(
            UserService userService,
            TokenService tokenService,
            GesprachDbContext dbContext,
            ILogger<UserLoginController> logger
            ) : base(dbContext, logger)
        {
            _userService = userService;
            _tokenService = tokenService;
        }

        /// <summary>
        /// 登入
        /// </summary>
        /// <param name="account">帳號</param>
        /// <param name="password">密碼</param>
        /// <param name="platform">確認密碼</param>
        /// <returns></returns>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<ResponseDataModel<LoginResponse>>> Login(
            [FromForm][Required][RegularExpression(Regexp.AdminAccountPattern)] string account,
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string password,
            [FromForm][Required] UserPlatform platform)
        {
            return await _userService.Login(account, password, platform);
        }

        [Authorize]
        [HttpGet("test-auth")]
        public ActionResult<string> TestUserAuth()
        {
            // 這裡可額外驗證是否為 User 身份
            var userId = User.Claims.FirstOrDefault(c => c.Type == AuthConstants.Claim.UserId)?.Value;
            if (userId == null)
            {
                return Unauthorized("不是 User 身份，拒絕存取");
            }

            return $"驗證成功，歡迎使用者 {userId}！";
        }

        /// <summary>
        /// 註冊
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<ResponseModel>> Register([FromBody] UserRegisterRequest request)
        {
            return await _userService.Register(request);
        }

        /// <summary>
        /// 取得個人資料
        /// </summary>
        /// <returns></returns>
        [Authorize]
        [HttpGet("info")]
        public async Task<ActionResult<ResponseDataModel<UserInformationResponse>>> GetInformation()
        {
            return await _userService.GetInformation(GetUserId().Value);
        }

        /// <summary>
        /// 根據id取得個人基本資料
        /// </summary>
        /// <param name="userid">要查資料的id</param>
        /// <returns></returns>
        [Authorize]
        [HttpGet("basicinfo")]
        public async Task<ActionResult<ResponseDataModel<UserBasicInformationResponse>>> GetBasicInformation(int userid)
        {
            return await _userService.GetBasicInformation(userid);
        }

        /// <summary>
        /// 修改頭貼
        /// </summary>
        /// <param name="imageUrl">頭貼url</param>
        /// <returns></returns>
        [Authorize]
        [HttpPost("changeimageurl")]
        public async Task<ActionResult<ResponseModel>> ChangeImageUrl(
            [FromForm][Required] string? imageUrl
            )
        {
            return await _userService.ChangeImageUrl(imageUrl, GetUserId().Value);
        }

        /// <summary>
        /// 更改暱稱
        /// </summary>
        /// <param name="nickname">新暱稱</param>
        /// <returns></returns>
        [Authorize]
        [HttpPost("changenickname")]
        public async Task<ResponseModel> ChangeNickName([FromForm][Required][RegularExpression(Regexp.NickNamePattern)] string? nickname)
        {
            return await _userService.ChangeNickName(nickname, GetUserId().Value);
        }

        /// <summary>
        /// 刪除帳號
        /// </summary>
        /// <param name="password">輸入密碼</param>
        /// <returns></returns>
        [Authorize]
        [HttpPost("delete")]
        public async Task<ResponseModel> Delete(string password)
        {
            return await _userService.Delete(GetUserId().Value, password);
        }

        /// <summary>
        /// 登出
        /// </summary>
        /// <param name="platform">登出平台</param>
        /// <returns></returns>
        [HttpPost("logout")]
        [Authorize]
        public async Task<ActionResult<ResponseModel>> Logout(
            [FromForm][Required] UserPlatform platform)
        {
            var user = HttpContext.User;
            // 從 JWT claim 中解析資料
            var userId = int.Parse(user.FindFirst(AuthConstants.Claim.UserId)?.Value ?? "0");
            var userGuid = Guid.Parse(user.FindFirst(AuthConstants.Claim.UserGuid)?.Value ?? Guid.Empty.ToString());

            return await _userService.Logout(userId, userGuid, platform);
        }

        /// <summary>
        /// 取得某用戶的黑名單清單
        /// </summary>
        /// <param name="userId">要查詢的用戶 ID</param>
        /// <returns></returns>
        [HttpGet("blacklist")]
        public async Task<ActionResult<ResponseDataModel<List<BlacklistUserResponse>>>> GetUserBlacklist([FromQuery] int userId)
        {
            return await _userService.GetBlacklist(userId);
        }

        /// <summary>
        /// 問題回饋
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("userproblem")]
        [AllowAnonymous]
        public async Task<ActionResult<ResponseModel>> UserProblem(UserProblemRequest request)
        {
            return await _userService.UserProblem(request);
        }

        [Authorize]
        [HttpPost("getwebsockettoken")]
        public async Task<ActionResult<ResponseDataModel<WsTokenResponse>>> GetWebSocketToken()
        {
            var user = HttpContext.User;
            // 從 JWT claim 中解析資料
            var userId = int.Parse(user.FindFirst(AuthConstants.Claim.UserId)?.Value ?? "0");
            var userGuid = Guid.Parse(user.FindFirst(AuthConstants.Claim.UserGuid)?.Value ?? Guid.Empty.ToString());
            var platform = user.FindFirst(AuthConstants.Claim.UserPlatform)?.Value ?? "web";

            return await _tokenService.GenerateWebSocketToken(userId, userGuid, platform);
        }
    }
}
