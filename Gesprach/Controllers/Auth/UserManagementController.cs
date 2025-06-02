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
        /// <returns></returns>
        [Authorize]
        [HttpGet("get/all")]
        public async Task<ActionResult<ResponseDataModel<List<UserPageItemResponse>>>> GetPageList(
            [FromQuery][StringLength(20)] string? keyword,
            [FromQuery] bool? isEnabled,
            [FromQuery] DateTime? createDateStartRange,
            [FromQuery] DateTime? createDateEndRange
            )
        {
            return await _userManagementService.GetPageList(keyword, isEnabled, createDateStartRange, createDateEndRange);
        }
    }
}
