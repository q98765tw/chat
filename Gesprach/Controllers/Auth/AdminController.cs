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
    [Tags("個人中心")]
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
        /// <returns></returns>
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<ResponseDataModel<LoginResponse>>> Login(
            [FromForm][Required][RegularExpression(Regexp.AdminAccountPattern)] string account,
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string password
            )
        {
            var httpContext = HttpContext;
            return await _adminService.Login(account, password, httpContext);
        }
    }
}
