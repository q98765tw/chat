using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Controllers.Base;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Dtos.Reponse.User;
using Gesprach.Dtos.Request.User;
using Gesprach.Services.Auth;
using Gesprach.Services.Users;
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
        public UserLoginController(
            UserService userService,
            GesprachDbContext dbContext,
            ILogger<UserLoginController> logger
            ) : base(dbContext, logger)
        {
            _userService = userService;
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
            return await _userService.GetInformation(GetUserId().Value, HttpContext);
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
    }
}
