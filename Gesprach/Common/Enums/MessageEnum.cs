namespace Gesprach.Common.Enums
{
    public class MessageEnum
    {
        public enum MessageType 
        {
            /// <summary>
            /// 一般文字
            /// </summary>
            text = 0,
            /// <summary>
            /// 照片或圖片
            /// </summary>
            image = 1,
            /// <summary>
            /// 影片
            /// </summary>
            video = 2,
            /// <summary>
            /// 一般檔案
            /// </summary>
            file = 3,
            /// <summary>
            /// 置頂訊息
            /// </summary>
            pinned = 4,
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
            /// 發送訊息
            /// </summary>
            SendMessage = 0,
            /// <summary>
            /// 撤回訊息
            /// </summary>
            WithdrawMessage = 1,
            /// <summary>
            /// 刪除訊息
            /// </summary>
            DeleteMessage = 2,
            /// <summary>
            /// 刪除聊天室訊息(對自己)
            /// </summary>
            DeleteRoomMessage = 3,
            /// <summary>
            /// 置頂訊息
            /// </summary>
            PinMessage = 4,
        }
    }
}
