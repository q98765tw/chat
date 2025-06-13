using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Controllers.Base;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Dtos.Reponse.User;
using Gesprach.Dtos.Request.Auth;
using Gesprach.Dtos.Request.User;
using Gesprach.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Net.Mime;

namespace Gesprach.Controllers.Auth
{
    [Tags("用戶管理")]
    [Route("api/usermanagement")]
    [ApiExplorerSettings(GroupName = SwaggerConst.GesprachDocs)]
    [Produces(MediaTypeNames.Application.Json)]
    [ApiController]
    public class UserManagementController : WebController
    {
        private readonly UserManagementService _userManagementService;
        public UserManagementController(
            GesprachDbContext dbContext,
            ILogger<UserManagementController> logger,
            UserManagementService userManagementService
        ) : base(dbContext, logger)
        {
            _userManagementService = userManagementService;
        }

        /// <summary>
        /// 用戶管理列表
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
        [Authorize]
        [Authorize(Policy = AuthConstants.Permission.ViewUserAccount)]
        [HttpGet("get/all")]
        public async Task<ActionResult<ResponsePagingDataModel<UserPageItemResponse>>> GetPageList(
            [FromQuery][StringLength(20)] string? keyword,
            [FromQuery] bool? isEnabled,
            [FromQuery] DateTime? createDateStartRange,
            [FromQuery] DateTime? createDateEndRange,
            [FromQuery][Required][Range(1, 999999)] int? pageIndex,
            [FromQuery][Required][Range(1, 100)] int? pageSize
            )
        {
            return await _userManagementService.GetPageList(keyword, isEnabled, createDateStartRange, createDateEndRange, pageIndex.Value, pageSize.Value);
        }

        /// <summary>
        /// 取得單一用戶資料
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        [Authorize]
        [Authorize(Policy = AuthConstants.Permission.ViewUserAccount)]
        [HttpGet("get")]
        public async Task<ResponseDataModel<UserInformationResponse>> GetInformation(int userId)
        {
            return await _userManagementService.GetInformation(userId);
        }

        /// <summary>
        /// 新增用戶
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [Authorize]
        [Authorize(Policy = AuthConstants.Permission.EditUserAccount)]
        [HttpPost("add")]
        public async Task<ActionResult<ResponseModel>> Add(UserRegisterRequest request)
        {
            return await _userManagementService.Add(request);
        }

        /// <summary>
        /// 編輯用戶
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [Authorize]
        [Authorize(Policy = AuthConstants.Permission.EditUserAccount)]
        [HttpPost("update")]
        public async Task<ResponseModel> Update(UpdateUserRequest request)
        {
            return await _userManagementService.Update(request);
        }

        /// <summary>
        /// 凍結/解凍用戶
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        [Authorize]
        [Authorize(Policy = AuthConstants.Permission.ThawUserAccount)]
        [HttpPost("freeze")]
        public async Task<ResponseModel> Freeze(int userId)
        {
            return await _userManagementService.Freeze(userId);
        }
    }
}
