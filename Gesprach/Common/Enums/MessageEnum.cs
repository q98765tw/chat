namespace Gesprach.Common.Enums
{
    public class MessageEnum
    {
        public enum MessageType 
        {
            /// <summary>
            /// 一般文字
            /// </summary>
            Text = 0,
            /// <summary>
            /// 照片或圖片
            /// </summary>
            image = 1,
        }
        public enum MessageState
        {
            /// <summary>
            /// 正常顯示
            /// </summary>
            Normal = 0,

            /// <summary>
            /// 撤回
            /// </summary>
            Withdrawn = 1,

            /// <summary>
            /// 刪除
            /// </summary>
            Deleted = 2,
        }
        public enum MessageHistoryAction
        {
            /// <summary>
            /// 發送消息
            /// </summary>
            SendMessage = 0,
            /// <summary>
            /// 撤回消息
            /// </summary>
            WithdrawMessage = 1,
            /// <summary>
            /// 刪除消息
            /// </summary>
            DeleteMessage = 2,
            /// <summary>
            /// 已讀
            /// </summary>
            Reed_Anchor = 3,
            /// <summary>
            /// 建立房間
            /// </summary>
            CreateRoom = 4,
            /// <summary>
            /// 訊息置頂
            /// </summary>
            Message_Pinned = 5,
            /// <summary>
            /// 訊息取消置頂
            /// </summary>
            Message_Unpinned = 6,
        }
    }
}
