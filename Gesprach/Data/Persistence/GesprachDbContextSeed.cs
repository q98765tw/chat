using Gesprach.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Gesprach.Data.Persistence
{
    public partial class GesprachDbContext
    {
        public static async Task SeedAsync(GesprachDbContext dbContext, ILogger logger, int retry = 0)
        {
            var retryForAvailability = retry;
            try
            {
                // 確認資料庫是否可用並執行遷移
                if (dbContext.Database.IsMySql())
                {
                    await dbContext.Database.EnsureCreatedAsync();
                }

                // 檢查並新增種子資料
                if (!await dbContext.Permissions.AnyAsync())
                {
                    await dbContext.Permissions.AddRangeAsync(GetPreconfiguredPermissions());
                    await dbContext.SaveChangesAsync();
                }

                if (!await dbContext.Roles.AnyAsync())
                {
                    await dbContext.Roles.AddRangeAsync(GetPreconfiguredRoles());
                    await dbContext.SaveChangesAsync();
                }

                if (!await dbContext.RolePermissions.AnyAsync())
                {
                    await dbContext.RolePermissions.AddRangeAsync(GetPreconfiguredRolePermissions());
                    await dbContext.SaveChangesAsync();
                }

                if (!await dbContext.Admins.AnyAsync())
                {
                    await dbContext.Admins.AddRangeAsync(GetPreconfiguredAdmins());
                    await dbContext.SaveChangesAsync();
                }
                if (!await dbContext.Users.AnyAsync())
                {
                    await dbContext.Users.AddRangeAsync(GetPreconfiguredUsers());
                    await dbContext.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                if (retryForAvailability >= 10) throw;

                retryForAvailability++;
                logger.LogError($"Error during seeding: {ex.Message}");
                await SeedAsync(dbContext, logger, retryForAvailability);
                throw;
            }
        }
        private static IEnumerable<Permission> GetPreconfiguredPermissions()
        {
            return new List<Permission>
            {
                new() { Id = 1, Name = "VIEW_ACCOUNT", Description = "帳號管理-檢視"},
                new() { Id = 2, Name = "EDIT_ACCOUNT", Description = "帳號管理-操作" },
                new() { Id = 3, Name = "VIEW_CUSTOMER", Description = "客戶資料管理-檢視" },
                new() { Id = 4, Name = "EDIT_CUSTOMER", Description = "客戶資料管理-操作" },
                new() { Id = 5, Name = "VIEW_INVENTORY", Description = "客戶庫存管理-檢視" },
                new() { Id = 6, Name = "EDIT_INVENTORY", Description = "客戶庫存管理-操作" },
                new() { Id = 7, Name = "VIEW_SHIPMENT", Description = "客戶出貨管理-檢視" },
                new() { Id = 8, Name = "EDIT_SHIPMENT", Description = "客戶出貨管理-操作" },
                new() { Id = 9, Name = "VIEW_PERMISSION", Description = "權限管理-檢視" },
                new() { Id = 10, Name = "EDIT_PERMISSION", Description = "權限管理-操作" },
                new() { Id = 11, Name = "VIEW_SYSTEM", Description = "系統維護-檢視" },
                new() { Id = 12, Name = "EDIT_SYSTEM", Description = "系統維護-操作" }
            };
        }

        private static IEnumerable<Role> GetPreconfiguredRoles()
        {
            return new List<Role>
            {
                new() { Id = 1, Name = "系統管理員",ModifiedBy = "System" , Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 2, Name = "內部員工",ModifiedBy = "System" , Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
            };
        }

        private static IEnumerable<RolePermission> GetPreconfiguredRolePermissions()
        {
            return new List<RolePermission>
            {
                new() { Id = 1, RoleId = 1, PermissionId = 1, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 2, RoleId = 1, PermissionId = 2, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 3, RoleId = 1, PermissionId = 3, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 4, RoleId = 1, PermissionId = 4, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 5, RoleId = 1, PermissionId = 5, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 6, RoleId = 1, PermissionId = 6, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 7, RoleId = 1, PermissionId = 7, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 8, RoleId = 1, PermissionId = 8, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 9, RoleId = 2, PermissionId = 3, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 10, RoleId = 2, PermissionId = 4, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 11, RoleId = 2, PermissionId = 5, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 12, RoleId = 2, PermissionId = 6, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 13, RoleId = 2, PermissionId = 7, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 14, RoleId = 2, PermissionId = 8, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 15, RoleId = 1, PermissionId = 9, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 16, RoleId = 1, PermissionId = 10, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 17, RoleId = 1, PermissionId = 11, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 18, RoleId = 1, PermissionId = 12, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) }
            };
        }
        private static IEnumerable<Admin> GetPreconfiguredAdmins()
        {
            var hasher = new PasswordHasher<Admin>();
            return new List<Admin>
            {
                new()
                {
                    Id = 1,
                    RoleId = 1,
                    Account = "admin",
                    Password = hasher.HashPassword(null, "root45185"),
                    NickName = "系統管理員",
                    IsEnabled = true,
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local),
                    ImageUrl = "%E9%A0%90%E8%A8%AD%E5%9C%96%E7%89%87.png",
                    IsGoogleAuthEnabled = false,
                },
                new()
                {
                    Id = 2,
                    RoleId = 2,
                    Account = "employee",
                    Password = hasher.HashPassword(null, "oneonetwotwo"),
                    NickName = "內部員工測試帳號",
                    IsEnabled = true,
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local),
                    ImageUrl = "%E9%A0%90%E8%A8%AD%E5%9C%96%E7%89%87.png",
                    IsGoogleAuthEnabled = false,
                }
            };
        }

        private static IEnumerable<User> GetPreconfiguredUsers()
        {
            var hasher = new PasswordHasher<User>();
            return new List<User>
            {
                new()
                {
                    Id = 1,
                    Account = "admin1",
                    Password = hasher.HashPassword(null, "qwe123"),
                    Avatar = "SampleAvatar.png",
                    CustomerID = 1,
                    DeptID = 1,
                    IsEnabled = true,
                    FailedLoginAttempts = 0,
                    NickName ="Ryan測試User帳號",
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local)
                },
                new()
                {
                    Id = 2,
                    Account = "admin2",
                    Password = hasher.HashPassword(null, "qwe123"),
                    Avatar = "SampleAvatar.png",
                    CustomerID = 1,
                    DeptID = 1,
                    IsEnabled = true,
                    FailedLoginAttempts = 0,
                    NickName ="Ryan測試User帳號2",
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local)
                },
            };
        }
    }
}
