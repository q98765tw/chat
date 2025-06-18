using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Controllers.Base;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Net.Mime;

namespace Gesprach.Controllers.Auth
{
    [Tags("登入/個人中心/令牌設置")]
    [Route("api/admin")]
    [ApiExplorerSettings(GroupName = SwaggerConst.GesprachDocs)]
    [Produces(MediaTypeNames.Application.Json)]
    [ApiController]
    public class AdminController : WebController
    {
        private readonly AdminService _adminService;
        public AdminController(
            GesprachDbContext dbContext,
            ILogger<AdminController> logger,
            AdminService adminService
        ) : base(dbContext, logger)
        {
            _adminService = adminService;
        }

        /// <summary>
        /// 登入
        /// </summary>
        /// <param name="account">帳號</param>
        /// <param name="password">密碼</param>
        /// <param name="otpAuthCode">Google 驗證器驗證碼</param>
        /// <param name="loginAddress">登入地址</param>
        /// <returns></returns>
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<ResponseDataModel<LoginResponse>>> Login(
            [FromForm][Required][RegularExpression(Regexp.AdminAccountPattern)] string account,
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string password,
            [FromForm][RegularExpression(Regexp.GoogleAuthPattern)] string? otpAuthCode,
            [FromForm] string? loginAddress = null
            )
        {
            var httpContext = HttpContext;
            return await _adminService.Login(account, password, httpContext, otpAuthCode, loginAddress);
        }

        /// <summary>
        /// 取得個人資料
        /// </summary>
        /// <returns></returns>
        [Authorize]
        [HttpGet("info")]
        public async Task<ActionResult<ResponseDataModel<InformationResponse>>> GetInformation()
        {
            return await _adminService.GetInformation(GetAdminId().Value, HttpContext);
        }

        /// <summary>
        /// 修改密碼
        /// </summary>
        /// <param name="oldPassword">舊密碼</param>
        /// <param name="newPassword">新密碼</param>
        /// <param name="passwordConfirm">確認新密碼</param>
        /// <returns></returns>
        [Authorize]
        [HttpPost("changepassword")]
        public async Task<ActionResult<ResponseDataModel<FailedAttemptResponse>>> ChangePassword(
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string oldPassword,
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string newPassword,
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string passwordConfirm
            )
        {
            return await _adminService.ChangePassword(GetAdminId().Value, oldPassword, newPassword, passwordConfirm);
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
            return await _adminService.ChangeImageUrl(imageUrl, GetAdminId().Value);
        }

        /// <summary>
        /// 產生 QR Code (SVG Base64) 並儲存密鑰
        /// </summary>
        [Authorize]
        [HttpPost("create")]
        public async Task<ActionResult<ResponseDataModel<GoogleAuthSetupResponse>>> Create()
        {
            var adminId = GetAdminId();
            if (adminId == null) return Unauthorized();

            var (qrCodeSvg, secret) = await _adminService.GenerateGoogleSecretAsync(adminId.Value);

            var result = new GoogleAuthSetupResponse
            {
                QrCodeSvgBase64 = qrCodeSvg,
                SecretKey = secret
            };

            return new ResponseDataModel<GoogleAuthSetupResponse>(result);
        }

        /// <summary>
        /// 綁定 Google 驗證器
        /// </summary>
        [Authorize]
        [HttpPost("bind")]
        public async Task<ActionResult<ResponseModel>> Bind([FromForm] string code)
        {
            var adminId = GetAdminId();
            if (adminId == null) return Unauthorized();

            var result = await _adminService.BindGoogleAuthAsync(adminId.Value, code);
            return result ? new ResponseModel(ResponseCode.SUCCESS) : new ResponseModel(ResponseCode.OTP_INVALID, "驗證碼錯誤");
        }

        /// <summary>
        /// 刪除 Google 驗證器
        /// </summary>
        [Authorize]
        [HttpPost("delete")]
        public async Task<ActionResult<ResponseModel>> Delete([FromForm] string code)
        {
            var adminId = GetAdminId();
            if (adminId == null) return Unauthorized();

            var result = await _adminService.DeleteGoogleAuthAsync(adminId.Value, code);
            return result ? new ResponseModel(ResponseCode.SUCCESS) : new ResponseModel(ResponseCode.OTP_INVALID, "驗證碼錯誤");
        }
        //改個測試
    }
}
