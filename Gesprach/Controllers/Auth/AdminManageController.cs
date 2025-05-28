using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Controllers.Base;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Dtos.Reponse.Upload;
using Gesprach.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Net.Mime;

namespace Gesprach.Controllers.Auth
{
    [Tags("後台帳號管理")]
    [Route("api/admin")]
    [ApiExplorerSettings(GroupName = SwaggerConst.GesprachDocs)]
    [Produces(MediaTypeNames.Application.Json)]
    [ApiController]
    public class AdminManageController : WebController
    {
        private readonly AdminService _adminService;
        public AdminManageController(
            GesprachDbContext dbContext,
            ILogger<AdminManageController> logger,
            AdminService adminService
        ) : base(dbContext, logger)
        {
            _adminService = adminService;
        }

        /// <summary>
        /// 後台帳號管理列表
        /// </summary>
        /// <remarks>
        /// 狀態預設是"全部"
        /// </remarks>
        /// <param name="keyword">關鍵字</param>
        /// <param name="isEnabled">狀態 啟用/停用</param>
        /// <param name="createDateStartRange">查詢建立時間開始範圍</param>
        /// <param name="createDateEndRange">查詢建立時間結束範圍</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.ViewAccount)]
        [HttpGet("get/all")]
        public async Task<ActionResult<ResponseDataModel<List<AdminPageItemResponse>>>> GetPageList(
            [FromQuery][StringLength(20)] string? keyword,
            [FromQuery] bool? isEnabled,
            [FromQuery] DateTime? createDateStartRange,
            [FromQuery] DateTime? createDateEndRange
            )
        {
            return await _adminService.GetPageList(keyword, isEnabled, createDateStartRange, createDateEndRange, GetAdminId().Value);
        }

        /// <summary>
        /// (取得角色列表)
        /// </summary>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.ViewAccount)]
        [HttpGet("get/rolelist")]
        public async Task<ActionResult<ResponseDataModel<List<RoleItemResponse>>>> GetRoleList()
        {
            return await _adminService.GetRoleList();
        }

        /// <summary>
        /// 新增後台帳號
        /// </summary>
        /// <param name="imageUrl">頭貼URL</param>
        /// <param name="nickName">暱稱</param>
        /// <param name="account">帳號</param>
        /// <param name="password">密碼</param>
        /// <param name="passwordConfirm">確認確認</param>
        /// <param name="roleId">角色 ID</param>
        /// <param name="isEnabled">狀態 啟用/停用</param>
        /// <param name="remark">備註</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.EditAccount)]
        [HttpPost("add")]
        public async Task<ActionResult<ResponseModel>> Add(
            [FromForm] string? imageUrl,
            [FromForm][Required][RegularExpression(Regexp.AdminNickNamePattern)] string nickName,
            [FromForm][Required][RegularExpression(Regexp.AdminAccountPattern)] string account,
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string password,
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string passwordConfirm,
            [FromForm][Required][Range(1, int.MaxValue)] int roleId,
            [FromForm] bool? isEnabled,
            [FromForm] string? remark
            )
        {
            var httpContext = HttpContext;
            return await _adminService.Add(imageUrl, nickName, account, password, passwordConfirm, roleId, isEnabled, remark, httpContext);
        }

        /// <summary>
        /// 取得單一帳號資料
        /// </summary>
        /// <param name="id">Admin ID</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.ViewAccount)]
        [HttpGet("get")]
        public async Task<ActionResult<ResponseDataModel<AdminDetailResponse>>> Get(
            [FromQuery][Required][Range(1, int.MaxValue)] int id
            )
        {
            return await _adminService.Get(id);
        }

        /// <summary>
        /// 編輯後台帳號
        /// </summary>
        /// <param name="imageUrl">頭貼URL</param>
        /// <param name="id">Admin ID</param>
        /// <param name="nickName">暱稱</param>
        /// <param name="password">密碼</param>
        /// <param name="passwordConfirm">確認密碼</param>
        /// <param name="roleId">角色ID</param>
        /// <param name="isEnabled">狀態 啟用/停用</param>
        /// <param name="remark">備註</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.EditAccount)]
        [HttpPost("update")]
        public async Task<ActionResult<ResponseModel>> Update(
            [FromForm] string? imageUrl,
            [FromForm][Required][Range(1, int.MaxValue)] int id,
            [FromForm][Required][RegularExpression(Regexp.AdminNickNamePattern)] string nickName,
            [FromForm][RegularExpression(Regexp.PasswordPattern)] string? password,
            [FromForm][RegularExpression(Regexp.PasswordPattern)] string? passwordConfirm,
            [FromForm][Required][Range(1, int.MaxValue)] int roleId,
            [FromForm] bool? isEnabled,
            [FromForm] string? remark
            )
        {
            return await _adminService.Update(imageUrl, id, nickName, password, passwordConfirm, roleId, isEnabled, remark);
        }

        /// <summary>
        /// 啟用/停用帳號
        /// </summary>
        /// <param name="id">Admin ID</param>
        /// <param name="isEnabled">啟用/停用</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.EditAccount)]
        [HttpPost("toggle")]
        public async Task<ActionResult<ResponseModel>> Toggle(
            [FromForm][Required][Range(1, int.MaxValue)] int id,
            [FromForm][Required] bool isEnabled
            )
        {
            return await _adminService.Toggle(id, isEnabled);
        }

        /// <summary>
        /// 上傳檔案
        /// </summary>
        /// <param name="file">限制只能png jpg 小於4MB</param>
        /// <returns></returns>
        [HttpPost("upload")]
        [Authorize]
        public async Task<ResponseDataModel<UploadResponse>> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return new(ResponseCode.FILE_NO_NAME);

            // 檢查檔案大小，最大 4MB
            if (file.Length > 4 * 1024 * 1024) // 4MB
            {
                return new(ResponseCode.FILE_SIZE_EXCEEDED);
            }

            // 檢查檔案格式，只允許 PNG 和 JPG
            var allowedExtensions = new[] { ".png", ".jpg", ".jpeg" };
            var fileExtension = Path.GetExtension(file.FileName)?.ToLower();
            if (!allowedExtensions.Contains(fileExtension))
            {
                return new(ResponseCode.FILE_FORMAT_NOT_ALLOWED);
            }

            // 確保目錄存在
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // 產生唯一檔名，避免覆蓋
            var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            // 儲存檔案
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // 回傳可存取的 URL
            //var fileUrl = $"{Request.Scheme}://{Request.Host}/uploads/{uniqueFileName}";
            UploadResponse uploadResponse = new UploadResponse()
            {
                ImageUrl = uniqueFileName,
            };

            // 回傳 ResponseDataModel，包含狀態碼及回應資料
            return new ResponseDataModel<UploadResponse>(uploadResponse, ResponseCode.SUCCESS);
        }
    }
}
