using Gesprach.Data.Entities;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using System.Data;
using static Gesprach.Common.AuthConstants;
using Permission = Gesprach.Data.Entities.Permission;

namespace Gesprach.Data.Persistence
{
    public partial class GesprachDbContext : DbContext, IDataProtectionKeyContext
    {
        public GesprachDbContext()
        {
        }

        public GesprachDbContext(DbContextOptions<GesprachDbContext> options) : base(options)
        {
        }

        public virtual DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

        // 管理員相關
        public virtual DbSet<Admin> Admins { get; set; }
        public virtual DbSet<Role> Roles { get; set; }
        public virtual DbSet<Permission> Permissions { get; set; }
        public virtual DbSet<RolePermission> RolePermissions { get; set; }
        public virtual DbSet<User> Users { get; set; }
        public virtual DbSet<Friend> Friends { get; set; }
        public virtual DbSet<ConactHistory> ConactHistories { get; set; }
        public virtual DbSet<FriendRequest> FriendRequests { get; set; }
        public virtual DbSet<Blacklist> Blacklists { get; set; }
        public virtual DbSet<Room> Rooms { get; set; }
        public virtual DbSet<RoomMember> RoomMembers { get; set; }
        public virtual DbSet<Message> Messages { get; set; }
        public virtual DbSet<MessageHistory> MessageHistories { get; set; }
        public virtual DbSet<UserProblem> UserProblems { get; set; }
        public virtual DbSet<BundleMessage> BundleMessages { get; set; }
        public virtual DbSet<PinnedMessage> PinnedMessages { get; set; }

        public virtual DbSet<Chatfile> Chatfiles { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // 指定資料庫的定序與字符集 ~ Unicode 9.0、不區分重音符號、不區分大小寫
            modelBuilder.UseCollation("utf8mb4_0900_ai_ci")
                .HasCharSet("utf8mb4");
            OnModelCreatingPartial(modelBuilder);

            // 管理員相關

            modelBuilder.Entity<Admin>(entity =>
            {
                entity.Property(e => e.Account)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(e => e.Password)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(e => e.NickName)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);

                entity.Property(e => e.ImageUrl)
                    .HasMaxLength(1000);

                entity.Property(e => e.LastLoginIp)
                    .HasMaxLength(50);

                entity.Property(e => e.LastLoggingTime)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);

                entity.Property(e => e.LastLoginAddress)
                    .HasMaxLength(50);

                entity.Property(e => e.Remark)
                    .HasMaxLength(50);

                entity.Property(e => e.IsEnabled)
                    .IsRequired()
                    .HasDefaultValue(true);

                entity.Property(e => e.AdminGuid);

                entity.Property(e => e.IsGoogleAuthEnabled)
                    .IsRequired();

                entity.Property(e => e.GoogleAuthKey);

                entity.HasOne(a => a.Role)
                    .WithMany(r => r.Admins)
                    .HasForeignKey(a => a.RoleId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_Admins_Roles_RoleId");
            });

            modelBuilder.Entity<Role>(entity =>
            {
                entity.Property(e => e.Name)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(e => e.ModifiedBy)
                    .HasMaxLength(40);

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<Permission>(entity =>
            {
                entity.Property(e => e.Name)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(50)
                    .IsRequired();
            });

            modelBuilder.Entity<RolePermission>(entity =>
            {
                entity.HasIndex(e => e.RoleId, "IX_RolePermissions_RoleId");

                entity.HasIndex(e => e.PermissionId, "IX_RolePermissions_PermissionId");

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);

                entity.HasOne(rp => rp.Role)
                    .WithMany(r => r.RolePermissions)
                    .HasForeignKey(rp => rp.RoleId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_RolePermissions_Roles_RoleId");

                entity.HasOne(rp => rp.Permission)
                    .WithMany(p => p.RolePermissions)
                    .HasForeignKey(rp => rp.PermissionId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_RolePermissions_Permissions_PermissionId");
            });
            
            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(e => e.Avatar)
                    .HasMaxLength(100);

                entity.Property(e => e.Account)
                     .HasMaxLength(40)
                     .IsRequired();

                entity.Property(e => e.Password)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(e => e.NickName)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(e => e.PhoneNumber)
                    .HasMaxLength(20);

                entity.Property(e => e.LastLoginIP)
                    .HasMaxLength(50);

                entity.Property(e => e.LockoutEnd)
                    .HasMaxLength(20);

                entity.Property(e => e.LastLoginTime)
                    .HasMaxLength(20);

                entity.Property(e => e.Note)
                    .HasMaxLength(200);

                entity.Property(e => e.WebLoginGuid);

                entity.Property(e => e.AppLoginGuid);

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<Friend>(entity =>
            {
                entity.Property(e => e.UserIdA)
                    .IsRequired();

                entity.Property(e => e.UserIdB)
                    .IsRequired();

                entity.Property(e => e.FriendStatus)
                    .IsRequired();

                entity.HasOne(d => d.UserA)
                    .WithMany(p => p.FriendRelationsAsUserA)
                    .HasForeignKey(d => d.UserIdA)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.UserB)
                    .WithMany(p => p.FriendRelationsAsUserB)
                    .HasForeignKey(d => d.UserIdB)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                // 加上索引
                entity.HasIndex(e => e.UserIdA);
                entity.HasIndex(e => e.UserIdB);
                entity.HasIndex(e => new { e.UserIdA, e.UserIdB }).IsUnique();

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<ConactHistory>(entity =>
            {
                // 加上索引
                entity.HasIndex(e => new { e.Id, e.UserId, e.TargetUserId }, "IX_ConactHistories_Id_UserId_TargetUserId");
                entity.HasIndex(e => e.UserId, "IX_ConactHistories_UserId");
                entity.HasIndex(e => e.TargetUserId, "IX_ConactHistories_TargetUserId");

                entity.Property(e => e.UserId)
                    .IsRequired();

                entity.Property(e => e.TargetUserId);

                entity.Property(e => e.Action)
                    .IsRequired();

                entity.HasOne(d => d.User)
                    .WithMany(p => p.ConactActionsAsInitiator)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.TargetUser)
                    .WithMany(p => p.ConactActionsAsTarget)
                    .HasForeignKey(d => d.TargetUserId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<FriendRequest>(entity =>
            {
                entity.Property(e => e.SenderUserId)
                    .IsRequired();

                entity.Property(e => e.ReceiverUserId)
                    .IsRequired();

                entity.Property(e => e.InviteFriendType)
                    .IsRequired();

                entity.HasOne(d => d.SenderUser)
                    .WithMany(p => p.FriendRequestsSent)
                    .HasForeignKey(d => d.SenderUserId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.ReceiverUser)
                    .WithMany(p => p.FriendRequestsReceived)
                    .HasForeignKey(d => d.ReceiverUserId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                // 加上索引
                entity.HasIndex(e => e.SenderUserId);
                entity.HasIndex(e => e.ReceiverUserId);
                entity.HasIndex(e => new { e.SenderUserId, e.ReceiverUserId }).IsUnique();

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<Blacklist>(entity =>
            {
                entity.HasIndex(e => e.BlackUserId, "IX_Blacklists_BlackUserId");

                entity.HasIndex(e => new { e.UserId, e.BlackUserId }, "IX_Blacklists_UserId_BlackUserId")
                    .IsUnique();

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);

                entity.HasOne(d => d.BlackUser)
                    .WithMany(p => p.BlacklistBlackUsers)
                    .HasForeignKey(d => d.BlackUserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.User)
                    .WithMany(p => p.BlacklistUsers)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Room>(entity =>
            {
                entity.Property(e => e.Type)
                    .IsRequired();

                entity.Property(e => e.State)
                    .IsRequired();

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<RoomMember>(entity =>
            {
                entity.HasIndex(e => e.RoomId, "IX_RoomMembers_RoomId");
                entity.HasIndex(e => e.UserId, "IX_RoomMembers_UserId");
                entity.HasIndex(e => new { e.RoomId, e.UserId }, "IX_RoomMembers_RoomId_UserId")
                    .IsUnique();

                entity.Property(e => e.State)
                    .IsRequired();

                entity.Property(e => e.Rule)
                    .IsRequired();

                entity.Property(e => e.PinTime)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);

                entity.Property(e => e.DeletedAt)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));
                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
                
                entity.HasOne(d => d.Room)
                    .WithMany(p => p.RoomMembers)
                    .HasForeignKey(d => d.RoomId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(d => d.User)
                    .WithMany(p => p.RoomMembers)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Message>(entity =>
            {
                entity.HasIndex(e => e.RoomId, "IX_Messages_RoomId");
                entity.HasIndex(e => e.UserId, "IX_Messages_UserId");
                entity.HasIndex(e => new { e.RoomId, e.UserId }, "IX_Messages_RoomId_UserId");
                entity.HasIndex(e => e.ChatfileId, "IX_Messages_ChatfileId");
                entity.HasIndex(e => e.PinMessageId, "IX_Messages_PinnedMessageId");
                entity.HasIndex(e => e.Create, "IX_Messages_Create");

                entity.Property(e => e.State)
                    .IsRequired();

                entity.Property(e => e.Type)
                    .IsRequired();

                entity.Property(e => e.Content)
                    .HasMaxLength(1000);

                entity.Property(e => e.FileUrl)
                    .HasMaxLength(1000);

                entity.Property(e => e.OrderIndex)
                    .HasDefaultValue(0);

                entity.Property(e => e.Uuid)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));
                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);

                entity.HasOne(d => d.Room)
                    .WithMany(p => p.Messages)
                    .HasForeignKey(d => d.RoomId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.User)
                    .WithMany()
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.BundleMessage)
                    .WithMany(p => p.Messages)
                    .HasForeignKey(d => d.BundleMessageId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(d => d.ReplyMessage)
                    .WithMany(p => p.InverseReplyMessage)
                    .HasForeignKey(d => d.ReplyMessageId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(d => d.Chatfile)
                    .WithMany()
                    .HasForeignKey(d => d.ChatfileId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(d => d.PinMessage)
                    .WithMany(p => p.InversePinnedMessage)
                    .HasForeignKey(d => d.PinMessageId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<MessageHistory>(entity =>
            {
                entity.HasIndex(e => e.RoomId, "IX_MessageHistories_RoomId");
                entity.HasIndex(e => e.UserId, "IX_MessageHistories_UserId");
                entity.HasIndex(e => new { e.RoomId, e.UserId }, "IX_MessageHistories_RoomId_UserId");
                entity.HasIndex(e => new { e.RoomId, e.Id }, "IX_MessageHistories_RoomId_Id");
                entity.HasIndex(e => e.MessageId, "IX_MessageHistories_MessageId");

                entity.Property(e => e.UserId)
                    .IsRequired();

                entity.Property(e => e.RoomId)
                    .IsRequired();

                entity.Property(e => e.Action)
                    .IsRequired();

                entity.HasOne(d => d.User)
                    .WithMany()
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.Room)
                    .WithMany()
                    .HasForeignKey(d => d.RoomId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.Message)
                    .WithMany()
                    .HasForeignKey(d => d.MessageId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.BundleMessage)
                    .WithMany(p => p.MessageHistories)
                    .HasForeignKey(d => d.BundleMessageId)
                    .OnDelete(DeleteBehavior.SetNull);


                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<Chatfile>(entity =>
            {
                entity.HasIndex(e => e.LastModified, "IX_Chatfiles_LastModified");

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null); 
            });

            modelBuilder.Entity<UserProblem>(entity =>
            {
                entity.Property(e => e.ProblemImage1)
                    .HasMaxLength(100);

                entity.Property(e => e.ProblemImage2)
                     .HasMaxLength(100);

                entity.Property(e => e.ProblemImage3)
                    .HasMaxLength(100);

                entity.Property(e => e.ProblemDescribe)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(e => e.Contact)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<BundleMessage>(entity =>
            {
                entity.Property(entity => entity.MessageRemark)
                    .HasMaxLength(200);

                entity.Property(e => e.Create)
                    .HasColumnType("timestamp(3)")
                    .HasConversion(
                        e => e,
                        e => DateTime.SpecifyKind(e, DateTimeKind.Utc));

                entity.Property(e => e.LastModified)
                    .IsConcurrencyToken()
                    .HasColumnType("timestamp(3)")
                        .HasConversion(
                        e => e,
                        e => e.HasValue ? DateTime.SpecifyKind(e.Value, DateTimeKind.Utc) : null);
            });

            modelBuilder.Entity<PinnedMessage>(entity =>
            {
                entity.HasOne(d => d.Room)
                    .WithMany(p => p.PinnedMessages)
                    .HasForeignKey(d => d.RoomId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.User)
                    .WithMany(p => p.PinnedMessages)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.Message)
                    .WithMany(p => p.PinnedMessages)
                    .HasForeignKey(d => d.MessageId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string connectionString = "Server=mysql;User ID=root;Password=P@ssw0rd;Database=HuaPeng;TreatTinyAsBoolean=False";

                ServerVersion serverVersion = ServerVersion.AutoDetect(connectionString);

                optionsBuilder.UseMySql(connectionString, serverVersion,
                    op =>
                    {
                        op.DefaultDataTypeMappings(m => m.WithClrBoolean(MySqlBooleanType.Bit1));
                        op.DefaultDataTypeMappings(m => m.WithClrDateTime(MySqlDateTimeType.Timestamp6));
                    });
            }
        }
    }
}
