using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Globalization;
using System.Net.Mime;

namespace Gesprach.Middlewares
{
    public class AdminStateChecker
    {
        private readonly RequestDelegate _next;

        public AdminStateChecker(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, GesprachDbContext dbContext)
        {
            // 未登入則直接進入下一個 middleware
            if (!context.User.Identity.IsAuthenticated)
            {
                await _next(context);
                return;
            }

            // 取得相關的 Claim 值
            var adminClaimValue = context.User.Claims.FirstOrDefault(c => c.Type == AuthConstants.Claim.AdminId)?.Value;
            var userClaimValue = context.User.Claims.FirstOrDefault(c => c.Type == AuthConstants.Claim.UserId)?.Value;

            // 判斷是否為管理員登入流程
            if (int.TryParse(adminClaimValue, out int adminId))
            {
                // 管理員登入流程：一次性取得管理員資料
                var admin = await dbContext.Admins.FirstOrDefaultAsync(a => a.Id == adminId);
                if (admin == null)
                {
                    await HandleStateAsync(context, ResponseCode.ADMIN_NOT_FOUND);
                    return;
                }

                // 檢查管理員帳號是否被停用
                if (!admin.IsEnabled)
                {
                    if (admin.FailedLoginAttempts >= 5)
                    {
                        await HandleStateAsync(context, ResponseCode.ACCOUNT_BANNED, 5);
                    }
                    else
                    {
                        await HandleStateAsync(context, ResponseCode.ACCOUNT_BANNED);
                    }
                    return;
                }

                // 檢查角色是否有被異動
                var roleClaimValue = context.User.Claims.FirstOrDefault(c => c.Type == AuthConstants.Claim.RoleId)?.Value;
                if (int.TryParse(roleClaimValue, out int tokenRoleId))
                {
                    // 若 Token 與資料庫內角色不一致，則認為權限已異動
                    if (admin.RoleId != tokenRoleId)
                    {
                        await HandleStateAsync(context, ResponseCode.PERMISSION_IS_MODIFIED);
                        return;
                    }

                    // 檢查角色內部權限修改時間是否一致
                    var tokenRoleModifiedTime = context.User.Claims.FirstOrDefault(c => c.Type == AuthConstants.Claim.RoleModifiedTime)?.Value;
                    var role = await dbContext.Roles.FirstOrDefaultAsync(r => r.Id == tokenRoleId);
                    string databaseRoleModifiedTime = "";
                    if (role != null && role.LastModified.HasValue)
                    {
                        databaseRoleModifiedTime = role.LastModified.Value.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);
                    }

                    if (!string.Equals(tokenRoleModifiedTime, databaseRoleModifiedTime))
                    {
                        await HandleStateAsync(context, ResponseCode.PERMISSION_IS_MODIFIED);
                        return;
                    }

                    //必須與最新的識別碼一致不然會踢除
                    string tokenAdminGuid = context.User.Claims.FirstOrDefault(x => x.Type == "AdminGuid")?.Value;
                    string adminGuid = (await dbContext.Admins.Where(x => x.Id == adminId).Select(x => x.AdminGuid).FirstOrDefaultAsync())?.ToString() ?? "";

                    if (!string.Equals(tokenAdminGuid, adminGuid))
                    {
                        await HandleStateAsync(context, ResponseCode.ADMINGUID_MISMATCH);
                        return;
                    }
                }
            }
            // 否則判斷是否為一般使用者登入流程
            else if (int.TryParse(userClaimValue, out int userId))
            {
                // 一次性取得使用者資料
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null)
                {
                    await HandleStateAsync(context, ResponseCode.USER_NOT_FOUND);
                    return;
                }

                // 檢查使用者帳號是否被凍結
                if (!user.IsEnabled)
                {
                    if (user.FailedLoginAttempts >= 5)
                    {
                        await HandleStateAsync(context, ResponseCode.ACCOUNT_BANNED, 5);
                    }
                    else
                    {
                        await HandleStateAsync(context, ResponseCode.ACCOUNT_BANNED);
                    }
                    return;
                }

                // 檢查使用者 DeptId 是否正確
                var deptClaimValue = context.User.Claims.FirstOrDefault(c => c.Type == AuthConstants.Claim.DeptId)?.Value;
                if (!int.TryParse(deptClaimValue, out int deptId))
                {
                    await HandleStateAsync(context, ResponseCode.DEPT_NOT_FOUND);
                    return;
                }
                if (user.DeptID != deptId)
                {
                    await HandleStateAsync(context, ResponseCode.DEPT_IS_MODIFIED);
                    return;
                }

                //檢查使用者LoginGuid 是否一致
                var GuidClaimValue = context.User.Claims.FirstOrDefault(c => c.Type == AuthConstants.Claim.UserGuid)?.Value;
                if (!Guid.TryParse(GuidClaimValue, out Guid loginGuid))
                {
                    await HandleStateAsync(context, ResponseCode.GUID_NOT_FOUND);
                    return;
                }
                if (user.LoginGuid != loginGuid)
                {
                    await HandleStateAsync(context, ResponseCode.GUID_NOT_MATCH);
                    return;
                }
            }
            else
            {
                // 若既沒有有效的 AdminId 也沒有 UserId，算admin的
                await HandleStateAsync(context, ResponseCode.ADMIN_NOT_FOUND);
                return;
            }

            //// 檢查 Customer 狀態 (若有提供 CustomerId)
            //var customerClaimValue = context.User.Claims.FirstOrDefault(c => c.Type == AuthConstants.Claim.CustomerId)?.Value;
            //if (int.TryParse(customerClaimValue, out int customerId))
            //{
            //    var customer = await dbContext.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
            //    if (customer == null)
            //    {
            //        await HandleStateAsync(context, ResponseCode.CUSTOMER_NOT_FOUND);
            //        return;
            //    }
            //    if (!customer.IsEnabled)
            //    {
            //        await HandleStateAsync(context, ResponseCode.CUSTOMER_BANNED);
            //        return;
            //    }
            //}

            // 所有驗證通過後，繼續呼叫下一個 middleware
            await _next(context);
        }

        private static async Task HandleStateAsync(HttpContext context, ResponseCode responseCode, int failedAttempts = 0)
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = MediaTypeNames.Application.Json;

            if (responseCode == ResponseCode.ACCOUNT_BANNED && failedAttempts >= 5)
            {
                var response = new ResponseDataModel<FailedAttemptResponse>
                {
                    Code = responseCode,
                    Data = new FailedAttemptResponse
                    {
                        FailedAttempts = failedAttempts
                    }
                };
                await context.Response.WriteAsync(JsonConvert.SerializeObject(response));
            }
            else
            {
                var responseModel = new ResponseModel(responseCode);
                await context.Response.WriteAsync(JsonConvert.SerializeObject(responseModel));
            }
        }
    }
}
