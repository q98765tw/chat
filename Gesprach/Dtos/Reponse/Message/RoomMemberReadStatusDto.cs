namespace Gesprach.Dtos.Reponse.Message
{
    public class RoomMemberReadStatusDto
    {
        public int UserId { get; set; }
        /// <summary>
        /// 已讀到哪一個message的Id
        /// </summary>
        public int? LastMessageAnchor { get; set; }
    }
}
