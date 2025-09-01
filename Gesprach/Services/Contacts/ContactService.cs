using Gesprach.Common;
using Gesprach.Common.Enums;
using Gesprach.Common.ViewModels;
using Gesprach.Data.Entities;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Contact;
using Gesprach.WebSockets.EventHandler;
using Gesprach.WebSockets.WsModels;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using static Gesprach.Common.Enums.FriendEnum;
using static Gesprach.Common.Enums.MessageEnum;
using static Gesprach.Common.Enums.RoomEnum;

namespace Gesprach.Services.Contacts
{
    public class ContactService : IContactService
    {
        private readonly GesprachDbContext _dbContext;
        private readonly ILogger<ContactService> _logger;
        private readonly RealtimeEventHandler _handler;
        public ContactService(
            GesprachDbContext dbContext,
            ILogger<ContactService> logger,
            RealtimeEventHandler handler)
        {
            _dbContext = dbContext;
            _logger = logger;
            _handler = handler;
        }
        public async Task<ResponseDataModel<List<ConactHistoryResponse>>> SyncConactHistoryAsync(int userId, int historyId)
        {
            // 撈出我的好友清單 (UserId/TargetUserId 都可能是我)
            var myFriendIds = await _dbContext.Friends
                .Where(f => f.UserIdA == userId || f.UserIdB == userId)
                .Select(f => f.UserIdA == userId ? f.UserIdB : f.UserIdA)
                .ToListAsync();

            var history = await _dbContext.ConactHistories
                .Where(o => o.Id > historyId)
                .Where(o =>
                    // 自己是發起人或被影響者
                    o.UserId == userId ||
                    o.TargetUserId == userId ||
                    // 或者好友更新了個人資料（全域事件）
                    (o.Action == FriendHistoryAction.Friend_Updated && myFriendIds.Contains(o.UserId))
                )
                .OrderBy(h => h.Id)
                .Select(o => new ConactHistoryResponse
                {
                    HistoryId = o.Id,
                    UserId = o.UserId,
                    TargetUserId = o.TargetUserId,
                    Action = o.Action
                })
                .ToListAsync();

            if (history == null || !history.Any())
            {
                return new(ResponseCode.SUCCESS);
            }

            return new(history);
        }

        public async Task<ResponseDataModel<SearchAccountResponse>> SearchAccountAsync(int userId, string account, string phone)
        {
            var user = _dbContext.Users.AsQueryable();
            if (!string.IsNullOrWhiteSpace(account))
            {
                user = user.Where(u => u.Account == account);
            }
            if (!string.IsNullOrWhiteSpace(phone))
            {
                user = user.Where(u => u.PhoneNumber == phone);
            }
            var userData = await user
                .Select(u => new SearchAccountResponse
                {
                    UserId = u.Id,
                    Avatar = u.Avatar,
                    NickName = u.NickName,
                    Account = u.Account,
                    InviteFriendType = InviteFriendType.pending // 預設為等待中
                })
                .FirstOrDefaultAsync();

            if (user == null || userData == null)
            {
                return new(ResponseCode.ACCOUNT_NOT_FOUND);
            }
            // 檢查是否已經是好友
            var isFriend = await _dbContext.Friends.AnyAsync(o =>
                (o.UserIdA == Math.Min(userId, userData.UserId) &&
                 o.UserIdB == Math.Max(userId, userData.UserId)));

            if (isFriend)
            {
                userData.InviteFriendType = InviteFriendType.accepted; // 已經是好友
            }
            else
            {
                // 檢查是否已經發送過請求
                var existingRequest = await _dbContext.FriendRequests
                    .Where(fr => fr.SenderUserId == userId && fr.ReceiverUserId == userData.UserId)
                    .FirstOrDefaultAsync();

                if (existingRequest == null)
                {
                    userData.InviteFriendType = InviteFriendType.no_request; // 已經發送過請求
                }
                else
                {
                    userData.InviteFriendType = existingRequest.InviteFriendType; // 已經發送過請求
                }
            }
            return new(userData);
        }
        public async Task<ResponseModel> SendFriendRequestAsync(int userIdA, int userIdB)
        {
            var sender = await _dbContext.Users.FindAsync(userIdA);
            var receiver = await _dbContext.Users.FindAsync(userIdB);
            if (sender == null || receiver == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            // 檢查是否為好友
            var isFriend = await _dbContext.Friends.AnyAsync(o =>
                (o.UserIdA == Math.Min(userIdA, userIdB) &&
                 o.UserIdB == Math.Max(userIdA, userIdB)));
            if (isFriend)
            {
                return new(ResponseCode.FRIEND_EXIST);
            }

            // 檢查好友滿額
            var receiverFriendCount = await _dbContext.Friends
                .CountAsync(o => o.UserIdA == userIdB || o.UserIdB == userIdB);
            if (receiverFriendCount >= AuthConstants.Constant.FriendMaxCount)
            {
                return new(ResponseCode.FRIEND_MAX_COUNT);
            }

            var existingRequest = await _dbContext.FriendRequests
                .Where(fr => fr.SenderUserId == userIdA && fr.ReceiverUserId == userIdB)
                .FirstOrDefaultAsync();

            if (existingRequest != null && existingRequest.InviteFriendType == InviteFriendType.accepted)
            {
                return new(ResponseCode.FRIEND_EXIST);
            }

            if (existingRequest != null && existingRequest.InviteFriendType == InviteFriendType.pending)
            {
                return new(ResponseCode.SUCCESS);
            }

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                if (existingRequest == null)
                {
                    var friendRequest = new FriendRequest
                    {
                        SenderUserId = userIdA,
                        ReceiverUserId = userIdB,
                        InviteFriendType = InviteFriendType.pending // 預設為等待中
                    };
                    await _dbContext.FriendRequests.AddAsync(friendRequest);
                }
                else
                {
                    existingRequest.InviteFriendType = InviteFriendType.pending; // 更新為等待中
                }

                var friendHistory = new ConactHistory
                {
                    UserId = userIdA,
                    TargetUserId = userIdB,
                    Action = FriendHistoryAction.Invite_friend_sent,
                };
                await _dbContext.ConactHistories.AddAsync(friendHistory);

                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                // ====== 發送 WS 通知 ======
                // 通知 Receiver（被邀請的人）
                await _handler.NewFriendInviteAsync(new NewFriendInviteEvent
                {
                    ReceiverId = userIdB,
                    InviterId = userIdA,
                    InviterName = sender.NickName
                });

                //  WS 通知自己
                await _handler.SendToUserAsync(
                    userIdA,
                    new
                    {
                        userId = userIdB,
                        message = "已發送好友邀請"
                    },
                    eventKey: "Invite_friend_sent",
                    type: WebSocketTypeEnum.Invite_friend_sent
                );

                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending friend request");
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR);
            }
        }

        /// <summary>
        /// 接受好友邀請
        /// </summary>
        /// <param name="receiverUserId"></param>
        /// <param name="senderUserId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> AcceptFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            var request = await _dbContext.FriendRequests
                .FirstOrDefaultAsync(fr => fr.SenderUserId == senderUserId && fr.ReceiverUserId == receiverUserId);
            if (request == null)
            {
                return new(ResponseCode.REQUEST_NOT_FOUND);
            }
            if (request.InviteFriendType != InviteFriendType.pending)
            {
                return new(ResponseCode.BAD_REQUEST);
            }

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 更新好友請求狀態為已接受
                request.InviteFriendType = InviteFriendType.accepted;
                _dbContext.FriendRequests.Update(request);

                // 新增好友關係
                var friend = new Friend
                {
                    UserIdA = Math.Min(receiverUserId, senderUserId),
                    UserIdB = Math.Max(receiverUserId, senderUserId)
                };
                await _dbContext.Friends.AddAsync(friend);

                // 新增聯絡歷史紀錄
                var history = new ConactHistory
                {
                    UserId = receiverUserId,
                    TargetUserId = senderUserId,
                    Action = FriendHistoryAction.Invite_friend_accepted
                };
                await _dbContext.ConactHistories.AddAsync(history);

                // 新增房間
                var room = new Gesprach.Data.Entities.Room
                {
                    Type = RoomType.One,
                    State = RoomState.Normal,
                };
                await _dbContext.Rooms.AddAsync(room);
                await _dbContext.SaveChangesAsync();

                // 新增房間成員
                await _dbContext.RoomMembers.AddRangeAsync(
                    new RoomMember
                    {
                        UserId = receiverUserId,
                        RoomId = room.Id,
                        Rule = MemberRule.Normal,
                        State = MemberState.Join
                    },
                    new RoomMember
                    {
                        UserId = senderUserId,
                        RoomId = room.Id,
                        Rule = MemberRule.Normal,
                        State = MemberState.Join
                    }
                );

                await _dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                // 查詢雙方暱稱
                var receiver = await _dbContext.Users.FindAsync(receiverUserId);
                var sender = await _dbContext.Users.FindAsync(senderUserId);

                // 加入 historyId
                await _handler.FriendInviteAcceptedAsync(new FriendInviteAcceptedEvent
                {
                    ReceiverId = senderUserId,
                    AccepterId = receiverUserId,
                    AccepterName = receiver?.NickName,
                    RoomId = room.Id,
                });

                await _handler.FriendInviteAcceptedAsync(new FriendInviteAcceptedEvent
                {
                    ReceiverId = receiverUserId,
                    AccepterId = senderUserId,
                    AccepterName = sender?.NickName,
                    RoomId = room.Id,
                });

                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error accepting friend request");
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR);
            }
        }

        /// <summary>
        /// 拒絕好友邀請
        /// </summary>
        /// <param name="receiverUserId"></param>
        /// <param name="senderUserId"></param>
        /// <returns></returns>
        public async Task<ResponseModel> RejectFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            var request = await _dbContext.FriendRequests
                .Where(fr => fr.SenderUserId == senderUserId && fr.ReceiverUserId == receiverUserId)
                .FirstOrDefaultAsync();
            if (request == null)
            {
                return new(ResponseCode.REQUEST_NOT_FOUND);
            }
            if (request.InviteFriendType != InviteFriendType.pending)
            {
                return new(ResponseCode.BAD_REQUEST);
            }
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // 更新好友請求狀態為已拒絕
                request.InviteFriendType = InviteFriendType.no_request;
                _dbContext.FriendRequests.Update(request);
                // 新增聯絡歷史紀錄
                var history = new ConactHistory
                {
                    UserId = receiverUserId,
                    TargetUserId = senderUserId,
                    Action = FriendHistoryAction.Invite_friend_rejected
                };
                await _dbContext.ConactHistories.AddAsync(history);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting friend request");
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR);
            }
        }
        /// <summary>
        /// 移除好友
        /// </summary>
        /// <param name="userIdA"></param>
        /// <param name="userIdB"></param>
        /// <returns></returns>
        public async Task<ResponseModel> RemoveFriendAsync(int userIdA, int userIdB)
        {
            var sender = await _dbContext.Users.FindAsync(userIdA);
            var receiver = await _dbContext.Users.FindAsync(userIdB);
            if (sender == null || receiver == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            // 檢查是否為好友
            var friend = await _dbContext.Friends
                .Where(o => o.UserIdA == Math.Min(userIdA, userIdB) &&
                            o.UserIdB == Math.Max(userIdA, userIdB))
                .FirstOrDefaultAsync();

            if (friend == null)
            {
                return new(ResponseCode.FRIEND_NOT_FOUND);
            }

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                _dbContext.Friends.Remove(friend);

                var friendRequest = await _dbContext.FriendRequests
                    .Where(fr => (fr.SenderUserId == userIdA && fr.ReceiverUserId == userIdB) ||
                                 (fr.SenderUserId == userIdB && fr.ReceiverUserId == userIdA))
                    .FirstOrDefaultAsync();

                if (friendRequest != null)
                {
                    _dbContext.FriendRequests.Remove(friendRequest);
                }

                var history = new ConactHistory
                {
                    UserId = userIdA,
                    TargetUserId = userIdB,
                    Action = FriendHistoryAction.Friend_removed
                };
                await _dbContext.ConactHistories.AddAsync(history);

                // 找到雙方對應的 1v1 房間
                var room = await _dbContext.Rooms
                    .Where(r => r.Type == RoomType.One)
                    .Where(r => _dbContext.RoomMembers.Any(m => m.RoomId == r.Id && m.UserId == userIdA) &&
                                _dbContext.RoomMembers.Any(m => m.RoomId == r.Id && m.UserId == userIdB))
                    .FirstOrDefaultAsync();

                if (room != null)
                {
                    room.State = RoomState.Deleted;

                    var roomMembers = await _dbContext.RoomMembers
                        .Where(rm => rm.RoomId == room.Id &&
                                     (rm.UserId == userIdA || rm.UserId == userIdB))
                        .ToListAsync();

                    foreach (var member in roomMembers)
                    {
                        member.State = MemberState.Quit; // 或者你要新增 MemberState.Deleted
                        _dbContext.RoomMembers.Update(member);
                    }
                }

                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                // WS 通知自己
                await _handler.SendToUserAsync(
                    userIdA,
                    new
                    {
                        userId = userIdB,
                        message = "好友已移除"
                    },
                    eventKey: "friend_removed",
                    type: WebSocketTypeEnum.Friend_removed
                );

                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing friend");
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR);
            }
        }

        public async Task<ResponseModel> AddBlacklistAsync(int userId, int blackUserId)
        {
            var sender = await _dbContext.Users.FindAsync(userId);
            var receiver = await _dbContext.Users.FindAsync(blackUserId);
            if (sender == null || receiver == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            var isBlacklisted = await _dbContext.Blacklists.AnyAsync(o =>
                o.UserId == userId && o.BlackUserId == blackUserId);

            if (isBlacklisted)
            {
                return new(ResponseCode.SUCCESS);
            }

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var blacklist = new Blacklist
                {
                    UserId = userId,
                    BlackUserId = blackUserId
                };
                await _dbContext.Blacklists.AddAsync(blacklist);

                var history = new ConactHistory
                {
                    UserId = userId,
                    TargetUserId = blackUserId,
                    Action = FriendHistoryAction.Blacklist_added
                };
                await _dbContext.ConactHistories.AddAsync(history);

                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                //  WS 通知自己
                await _handler.SendToUserAsync(
                    userId,
                    new
                    {
                        blackUserId,
                        message = "已加入黑名單"
                    },
                    eventKey: "blacklist_added",
                    type: WebSocketTypeEnum.Blacklist_added
                );

                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding to blacklist");
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR);
            }
        }

        public async Task<ResponseModel> RemoveBlacklistAsync(int userId, List<int> blackUserIds)
        {
            var sender = await _dbContext.Users.FindAsync(userId);
            if (sender == null)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            var receivers = await _dbContext.Users
                .Where(u => blackUserIds.Contains(u.Id))
                .ToListAsync();

            if (receivers.Count != blackUserIds.Count)
            {
                return new(ResponseCode.USER_NOT_FOUND);
            }

            var blacklists = await _dbContext.Blacklists
                .Where(o => o.UserId == userId && blackUserIds.Contains(o.BlackUserId))
                .ToListAsync();

            if (!blacklists.Any())
            {
                return new(ResponseCode.BLACKLIST_NOT_FOUND);
            }

            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                _dbContext.Blacklists.RemoveRange(blacklists);

                var histories = blacklists.Select(b => new ConactHistory
                {
                    UserId = b.UserId,
                    TargetUserId = b.BlackUserId,
                    Action = FriendHistoryAction.Blacklist_removed
                }).ToList();

                await _dbContext.ConactHistories.AddRangeAsync(histories);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                //  WS 通知自己
                foreach (var blackUserId in blackUserIds)
                {
                    await _handler.SendToUserAsync(
                        userId,
                        new
                        {
                            blackUserId,
                            message = "已移除黑名單"
                        },
                        eventKey: "blacklist_removed",
                        type: WebSocketTypeEnum.Blacklist_removed
                    );
                }

                return new(ResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing blacklists");
                await transaction.RollbackAsync();
                return new(ResponseCode.ERROR);
            }
        }

    }
}
