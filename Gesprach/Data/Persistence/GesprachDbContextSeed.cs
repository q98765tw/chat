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
                if (!await dbContext.Rooms.AnyAsync())
                {
                    await dbContext.Rooms.AddRangeAsync(GetPreconfiguredRooms());
                    await dbContext.SaveChangesAsync();
                }
                if (!await dbContext.RoomMembers.AnyAsync())
                {
                    await dbContext.RoomMembers.AddRangeAsync(GetPreconfiguredRoomMembers());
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
                new() { Id = 1, Name = "VIEW_ADMIN_ACCOUNT", Description = "管理員帳號管理-檢視內容"},
                new() { Id = 2, Name = "EDIT_ADMIN_ACCOUNT", Description = "管理員帳號管理-新增編輯" },
                new() { Id = 3, Name = "THAW_ADMIN_ACCOUNT", Description = "管理員帳號管理-凍結解凍" },
                new() { Id = 4, Name = "VIEW_ROLE", Description = "角色管理-檢視內容" },
                new() { Id = 5, Name = "EDIT_ROLE", Description = "角色管理-新增編輯" },
                new() { Id = 6, Name = "VIEW_USER_ACCOUNT", Description = "用戶帳號管理-檢視內容" },
                new() { Id = 7, Name = "EDIT_USER_ACCOUNT", Description = "用戶帳號管理-新增編輯" },
                new() { Id = 8, Name = "THAW_USER_ACCOUNT", Description = "用戶帳號管理-凍結解凍" },
            };
        }

        private static IEnumerable<Role> GetPreconfiguredRoles()
        {
            return new List<Role>
            {
                new() { Id = 1, Name = "系統管理員",ModifiedBy = "System" , Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 2, Name = "大老闆",ModifiedBy = "System" , Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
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
                new() { Id = 9, RoleId = 2, PermissionId = 1, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 10, RoleId = 2, PermissionId = 2, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 11, RoleId = 2, PermissionId = 3, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 12, RoleId = 2, PermissionId = 4, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 13, RoleId = 2, PermissionId = 5, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 14, RoleId = 2, PermissionId = 6, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 15, RoleId = 2, PermissionId = 7, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) },
                new() { Id = 16, RoleId = 2, PermissionId = 8, Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local) }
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
                    Account = "user1",
                    Password = hasher.HashPassword(null, "qwe123"),
                    Avatar = "SampleAvatar.png",
                    FriendNumber = 5,
                    Gender = Common.Enums.Gender.不公開,
                    CountryCode = Common.Enums.CountryCode.Taiwan,
                    PhoneNumber = "0912345678",
                    IsEnabled = true,
                    IsManuallyDisabled = false,
                    FailedLoginAttempts = 0,
                    NickName ="測試User帳號",
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local)
                },
                new()
                {
                    Id = 2,
                    Account = "user2",
                    Password = hasher.HashPassword(null, "qwe123"),
                    Avatar = "SampleAvatar.png",
                    FriendNumber = 3,
                    Gender = Common.Enums.Gender.男,
                    CountryCode = Common.Enums.CountryCode.China,
                    PhoneNumber = "0987654321",
                    IsEnabled = true,
                    IsManuallyDisabled = false,
                    FailedLoginAttempts = 0,
                    NickName ="測試User帳號2",
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local)
                },
            };
        }

        private static IEnumerable<Room> GetPreconfiguredRooms()
        {
            return new List<Room>
            { 
                new()
                {
                    Id = 1,
                    Type = Common.Enums.RoomEnum.RoomType.One,
                    State = Common.Enums.RoomEnum.RoomState.Normal,
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local)
                },
            };
        }
        private static IEnumerable<RoomMember> GetPreconfiguredRoomMembers()
        {
            return new List<RoomMember>
            {
                new()
                {
                    Id = 1,
                    RoomId = 1,
                    UserId = 1,
                    State = Common.Enums.RoomEnum.MemberState.Join,
                    Rule = Common.Enums.RoomEnum.MemberRule.Normal,
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local)
                },
                new()
                {
                    Id = 2,
                    RoomId = 1,
                    UserId = 2,
                    State = Common.Enums.RoomEnum.MemberState.Join,
                    Rule = Common.Enums.RoomEnum.MemberRule.Normal,
                    Create = new DateTime(2024, 11, 20, 15, 00, 00, DateTimeKind.Local)
                }
            };
        }
    }
}
