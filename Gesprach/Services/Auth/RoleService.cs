using Gesprach.Common;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Auth;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Gesprach.Services.Auth
{
    public partial class RoleService
    {
        private readonly GesprachDbContext _dbContext;
        private readonly ILogger<RoleService> _logger;

        private static readonly Regex PermissionCodeRegex = Regexp.PermissionCode();

        public RoleService(GesprachDbContext dbContext, ILogger<RoleService> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<ResponsePagingDataModel<RolePageItemResponse>> GetPageList(
            string? keyword,
            int pageIndex,
            int pageSize,
            DateTime? createDateStartRange = null,
            DateTime? createDateEndRange = null)
        {
            IQueryable<RolePageItemResponse> query = _dbContext.Roles
                .Select(x => new RolePageItemResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                    ModifiedBy = x.ModifiedBy,
                    Create = x.Create
                });

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(x => x.Name.Contains(keyword));
            }

            if (createDateStartRange != null && createDateEndRange != null)
            {
                query = query.Where(x => x.Create >= createDateStartRange && x.Create <= createDateEndRange);
            }

            int count = await query.CountAsync();

            var skip = (pageIndex - 1) * pageSize;

            List<RolePageItemResponse> pageData = await query
                .AsNoTracking()
                .OrderByDescending(x => x.Id)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync();

            return new(count, pageData);
        }

        public async Task<ResponseModel> Add(int adminId, string name, IEnumerable<string> permissions)
        {
            string modifiedBy = await _dbContext.Admins
                .AsNoTracking()
                .Where(x => x.Id == adminId)
                .Select(x => x.Account)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(modifiedBy))
            {
                return new(ResponseCode.ADMIN_NOT_FOUND);
            }

            if (await _dbContext.Roles.AnyAsync(x => x.Name == name))
            {
                return new(ResponseCode.ROLE_NAME_EXIST);
            }

            // 檢查權限格式
            var permissionSet = new HashSet<string>(permissions);
            if (!permissionSet.All(p => PermissionCodeRegex.IsMatch(p)))
            {
                return new(ResponseCode.BAD_PARAMS, "permissions");
            }

            // 檢查權限是否存在
            var permissionExists = await _dbContext.Permissions
                .AsNoTracking()
                .Where(p => permissionSet.Contains(p.Name))
                .Select(p => p.Id)
                .ToListAsync();

            if (permissionExists.Count != permissions.Count())
            {
                return new(ResponseCode.PERMISSION_NOT_MATCH);
            }

            // 新增角色
            var role = new Role
            {
                Name = name,
                ModifiedBy = modifiedBy,
            };
            await _dbContext.Roles.AddAsync(role);
            await _dbContext.SaveChangesAsync();

            // 新增權限
            var rolePermissions = permissionExists.Select(permissionId => new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permissionId
            });
            await _dbContext.RolePermissions.AddRangeAsync(rolePermissions);
            await _dbContext.SaveChangesAsync();

            return new(ResponseCode.SUCCESS);
        }

        public async Task<ResponseDataModel<RoleDetailResponse>> Get(int roleId)
        {
            RoleDetailResponse response = await _dbContext.Roles
                .AsNoTracking()
                .Where(x => x.Id == roleId)
                .Select(x => new RoleDetailResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                })
                .FirstOrDefaultAsync();

            if (response == null)
            {
                return new(ResponseCode.ROLE_NOT_FOUND);
            }

            List<string> permissions = await _dbContext.RolePermissions
                .AsNoTracking()
                .Where(x => x.RoleId == roleId)
                .Select(x => x.Permission.Name)
                .ToListAsync();

            response.Permissions = permissions;

            return new(response);
        }

        public async Task<ResponseModel> Update(int adminId, int roleId, string name, IEnumerable<string> permissions)
        {
            string modifiedBy = await _dbContext.Admins
                .AsNoTracking()
                .Where(x => x.Id == adminId)
                .Select(x => x.Account)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(modifiedBy))
            {
                return new(ResponseCode.ADMIN_NOT_FOUND);
            }

            Role role = await _dbContext.Roles.FindAsync(roleId);
            if (role == null)
            {
                return new(ResponseCode.ROLE_NOT_FOUND);
            }

            // 不可異動系統管理員
            if (role.Id == 1)
            {
                return new(ResponseCode.ADMINISTRATOR_CANNOT_EDIT);
            }

            // 角色名稱異動
            if (!string.Equals(role.Name, name))
            {
                if (await _dbContext.Roles.AnyAsync(x => x.Name == name && x.Id != roleId))
                {
                    return new(ResponseCode.ROLE_NAME_EXIST);
                }
                role.Name = name;
                role.ModifiedBy = modifiedBy;
            }

            // 檢查權限格式
            var permissionSet = new HashSet<string>(permissions);
            if (!permissionSet.All(p => PermissionCodeRegex.IsMatch(p)))
            {
                return new(ResponseCode.BAD_PARAMS, "permissions");
            }

            // 檢查權限是否存在
            var permissionExists = await _dbContext.Permissions
                .AsNoTracking()
                .Where(p => permissionSet.Contains(p.Name))
                .Select(p => p.Id)
                .ToListAsync();

            if (permissionExists.Count != permissions.Count())
            {
                return new(ResponseCode.PERMISSION_NOT_MATCH);
            }

            var oldPermissions = await _dbContext.RolePermissions
                .Where(x => x.RoleId == roleId)
                .Select(rp => rp.PermissionId)
                .ToListAsync();

            // 移除不需要的權限
            IEnumerable<int> removePermissions = oldPermissions.Except(permissionExists);
            if (removePermissions.Any())
            {
                var removeRolePermissions = await _dbContext.RolePermissions
                    .Where(rp => rp.RoleId == roleId && removePermissions.Contains(rp.PermissionId))
                    .ToListAsync();
                _dbContext.RolePermissions.RemoveRange(removeRolePermissions);
                role.SetLastModified();
                role.ModifiedBy = modifiedBy;
            }

            // 新增需要的權限
            IEnumerable<int> addPermissions = permissionExists.Except(oldPermissions);
            if (addPermissions.Any())
            {
                var addRolePermissions = addPermissions.Select(p => new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = p
                });
                await _dbContext.RolePermissions.AddRangeAsync(addRolePermissions);
                role.SetLastModified();
                role.ModifiedBy = modifiedBy;
            }

            await _dbContext.SaveChangesAsync();
            return new(ResponseCode.SUCCESS);
        }

        public async Task<ResponseDataModel<List<int>>> Remove(int roleId)
        {
            Role role = await _dbContext.Roles.FindAsync(roleId);
            if (role == null)
            {
                return new(ResponseCode.ROLE_NOT_FOUND);
            }

            // 不可異動系統管理員本身
            if (role.Id == 1)
            {
                return new(ResponseCode.ADMINISTRATOR_CANNOT_EDIT);
            }

            // 找出目前使用這個角色的 Admin
            var adminsToUpdate = await _dbContext.Admins
                .Where(a => a.RoleId == roleId)
                .ToListAsync();

            // 取得預設系統管理員角色（RoleId = 1）
            Role defaultRole = await _dbContext.Roles.FirstOrDefaultAsync(r => r.Id == 1);

            // 將使用該角色的帳號轉為預設角色
            foreach (var admin in adminsToUpdate)
            {
                admin.RoleId = defaultRole.Id;
                admin.SetLastModified(); // 審計欄位
            }

            // 刪除角色與其對應的權限
            var rolePermissions = _dbContext.RolePermissions
                .Where(x => x.RoleId == roleId);

            _dbContext.RolePermissions.RemoveRange(rolePermissions);
            _dbContext.Roles.Remove(role);

            await _dbContext.SaveChangesAsync();

            var affectedAdminIds = adminsToUpdate.Select(a => a.Id).ToList();

            string message = affectedAdminIds.Any()
                ? "確認刪除，目前使用該角色的帳號將切換為預設角色。"
                : "角色已成功刪除。";

            return new ResponseDataModel<List<int>>(affectedAdminIds, ResponseCode.SUCCESS)
            {
                Message = message
            };
        }
    }
}
