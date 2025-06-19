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
    [Tags("後台-帳號管理-角色管理")]
    [Route("api/role")]
    [ApiExplorerSettings(GroupName = SwaggerConst.GesprachDocs)]
    [Produces(MediaTypeNames.Application.Json)]
    [ApiController]
    public class RoleManageController : WebController
    {
        private readonly RoleService _roleService;
        public RoleManageController(
            GesprachDbContext dbContext,
            ILogger<RoleManageController> logger,
            RoleService roleService
        ) : base(dbContext, logger)
        {
            _roleService = roleService;
        }

        /// <summary>
        /// 後台角色管理列表
        /// </summary>
        /// <param name="keyword">關鍵字</param>
        /// <param name="createDateStartRange">查詢建立時間開始範圍</param>
        /// <param name="createDateEndRange">查詢建立時間結束範圍</param>
        /// <param name="pageIndex">頁數</param>
        /// <param name="pageSize">筆數</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.ViewRole)]
        [HttpGet("get/all")]
        public async Task<ActionResult<ResponsePagingDataModel<RolePageItemResponse>>> GetPageList(
            [FromQuery][StringLength(10)] string? keyword,
            [FromQuery] DateTime? createDateStartRange,
            [FromQuery] DateTime? createDateEndRange,
            [FromQuery][Required][Range(1, 999999)] int? pageIndex,
            [FromQuery][Required][Range(1, 100)] int? pageSize
            )
        {
            return await _roleService.GetPageList(keyword, pageIndex.Value, pageSize.Value, createDateStartRange, createDateEndRange);
        }

        /// <summary>
        /// 新增角色
        /// </summary>
        /// <remarks>
        /// <para>權限代碼:</para>
        /// <pre>- VIEW_ADMIN_ACCOUNT    管理員帳號管理-檢視內容</pre>
        /// <pre>- EDIT_ADMIN_ACCOUNT    管理員帳號管理-新增編輯</pre>
        /// <pre>- THAW_ADMIN_ACCOUNT    管理員帳號管理-凍結解凍</pre>
        /// <pre>- VIEW_ROLE             角色管理-檢視內容</pre>
        /// <pre>- EDIT_ROLE             角色管理-新增編輯</pre>
        /// <pre>- VIEW_USER_ACCOUNT     用戶帳號管理-檢視內容</pre>
        /// <pre>- EDIT_USER_ACCOUNT     用戶帳號管理-新增編輯</pre>
        /// <pre>- THAW_USER_ACCOUNT     用戶帳號管理-凍結解凍</pre>
        /// </remarks>
        /// <param name="name">角色名稱</param>
        /// <param name="permissions">權限代碼陣列</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.EditRole)]
        [HttpPost("add")]
        public async Task<ActionResult<ResponseModel>> Add(
            [FromForm][Required][RegularExpression(Regexp.RoleNamePattern)] string name,
            [FromForm][Required] IEnumerable<string> permissions
            )
        {
            return await _roleService.Add(GetAdminId().Value, name, permissions);
        }

        /// <summary>
        /// 取得單一角色資料
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.ViewRole)]
        [HttpGet("get")]
        public async Task<ActionResult<ResponseDataModel<RoleDetailResponse>>> Get(
            [FromQuery][Required][Range(1, int.MaxValue)] int id
            )
        {
            return await _roleService.Get(id);
        }

        /// <summary>
        /// 更新角色
        /// </summary>
        /// <remarks>
        /// <para>權限代碼:</para>
        /// <pre>- VIEW_ADMIN_ACCOUNT    管理員帳號管理-檢視內容</pre>
        /// <pre>- EDIT_ADMIN_ACCOUNT    管理員帳號管理-新增編輯</pre>
        /// <pre>- THAW_ADMIN_ACCOUNT    管理員帳號管理-凍結解凍</pre>
        /// <pre>- VIEW_ROLE             角色管理-檢視內容</pre>
        /// <pre>- EDIT_ROLE             角色管理-新增編輯</pre>
        /// <pre>- VIEW_USER_ACCOUNT     用戶帳號管理-檢視內容</pre>
        /// <pre>- EDIT_USER_ACCOUNT     用戶帳號管理-新增編輯</pre>
        /// <pre>- THAW_USER_ACCOUNT     用戶帳號管理-凍結解凍</pre>
        /// </remarks>
        /// <param name="id">角色ID</param>
        /// <param name="name">角色名稱</param>
        /// <param name="permissions">權限代碼陣列</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.EditRole)]
        [HttpPost("update")]
        public async Task<ActionResult<ResponseModel>> Update(
            [FromForm][Required][Range(1, int.MaxValue)] int id,
            [FromForm][Required][RegularExpression(Regexp.RoleNamePattern)] string name,
            [FromForm][Required] IEnumerable<string> permissions
            )
        {
            return await _roleService.Update(GetAdminId().Value, id, name, permissions);
        }

        /// <summary>
        /// 刪除角色
        /// </summary>
        /// <param name="id">角色ID</param>
        /// <returns></returns>
        [Authorize(Policy = AuthConstants.Permission.EditRole)]
        [HttpPost("remove")]
        public async Task<ResponseDataModel<List<int>>> Remove(
            [FromForm][Required][Range(1, int.MaxValue)] int id
            )
        {
            return await _roleService.Remove(id);
        }
    }
}
