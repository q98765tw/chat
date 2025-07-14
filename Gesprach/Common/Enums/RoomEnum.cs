namespace Gesprach.Common.Enums
{
    public class RoomEnum
    {
        public enum RoomType
        {
            /// <summary>
            /// 一對一
            /// </summary>
            One = 0,

            /// <summary>
            /// 群組
            /// </summary>
            Group = 1,
        }
        public enum RoomState
        {
            /// <summary>
            /// 正常
            /// </summary>
            Normal = 0,

            /// <summary>
            /// 已刪除
            /// </summary>
            Deleted = 1,
        }

        public enum MemberState
        {
            /// <summary>
            /// 未知
            /// </summary>
            Unknow = 0,

            /// <summary>
            /// 待審核
            /// </summary>
            Pending = 1,

            /// <summary>
            /// 已加入
            /// </summary>
            Join = 2,

            /// <summary>
            /// 已拒絕
            /// </summary>
            Reject = 3,

            /// <summary>
            /// 已退出
            /// </summary>
            Quit = 4,

            /// <summary>
            /// 已踢出
            /// </summary>
            KickOut = 5,

            /// <summary>
            /// 已解散
            /// </summary>
            Dismiss = 6,
        }

        public enum MemberRule
        {
            /// <summary>
            /// 一般成員
            /// </summary>
            Normal = 0,

            /// <summary>
            /// 群聊擁有者
            /// </summary>
            GroupOwner = 99,
        }
    }
}
