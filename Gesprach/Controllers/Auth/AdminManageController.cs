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
    [Tags("後台-帳號管理-帳號管理")]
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
        /// <param name="pageIndex">頁數</param>
        /// <param name="pageSize">筆數</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.ViewAdminAccount)]
        [HttpGet("get/all")]
        public async Task<ActionResult<ResponsePagingDataModel<AdminPageItemResponse>>> GetPageList(
            [FromQuery][StringLength(20)] string? keyword,
            [FromQuery] bool? isEnabled,
            [FromQuery] DateTime? createDateStartRange,
            [FromQuery] DateTime? createDateEndRange,
            [FromQuery][Required][Range(1, 999999)] int? pageIndex,
            [FromQuery][Required][Range(1, 100)] int? pageSize
            )
        {
            return await _adminService.GetPageList(keyword, isEnabled, createDateStartRange, createDateEndRange, pageIndex.Value, pageSize.Value);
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
        [Authorize(Policy = AuthConstants.Permission.EditAdminAccount)]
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
        [Authorize(Policy = AuthConstants.Permission.ViewAdminAccount)]
        [HttpGet("get")]
        public async Task<ActionResult<ResponseDataModel<AdminDetailResponse>>> Get(
            [FromQuery][Required][Range(1, int.MaxValue)] int id
            )
        {
            return await _adminService.Get(id);
        }

        /// <summary>
        /// 取得角色列表
        /// </summary>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.ViewAdminAccount)]
        [HttpGet("get/rolelist")]
        public async Task<ActionResult<ResponseDataModel<List<RoleItemResponse>>>> GetRoleList()
        {
            return await _adminService.GetRoleList();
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
        [Authorize(Policy = AuthConstants.Permission.EditAdminAccount)]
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
        /// 解凍/凍結帳號
        /// </summary>
        /// <param name="id">Admin ID</param>
        /// <param name="isEnabled">解凍/凍結</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.ThawAdminAccount)]
        [HttpPost("toggle")]
        public async Task<ActionResult<ResponseModel>> Toggle(
            [FromForm][Required][Range(1, int.MaxValue)] int id,
            [FromForm][Required] bool isEnabled
            )
        {
            return await _adminService.Toggle(id, isEnabled);
        }
    }
}
