using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Controllers.Base;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Gesprach.Services.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Net.Mime;

namespace Gesprach.Controllers.User
{
    [Tags("APP-登入")]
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

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<ResponseDataModel<LoginResponse>>> Login(
            [FromForm][Required][RegularExpression(Regexp.AdminAccountPattern)] string account,
            [FromForm][Required][RegularExpression(Regexp.PasswordPattern)] string password
            )
        {
            return await _userService.Login(account, password);
        }
    }
}
