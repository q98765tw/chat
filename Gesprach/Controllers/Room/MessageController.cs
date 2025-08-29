using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Controllers.Base;
using Gesprach.Controllers.User;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Request.Room;
using Gesprach.Services.Room;
using Gesprach.Services.Users;
using Gesprach.Services.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Net.Mime;

namespace Gesprach.Controllers.Room
{
    [Tags("APP-聊天")]
    [Route("api/message")]
    [ApiExplorerSettings(GroupName = SwaggerConst.APP)]
    [Produces(MediaTypeNames.Application.Json)]
    [Authorize]
    [ApiController]
    public class MessageController : WebController
    {
        private readonly IMessageService _messageService;
        private readonly TokenService _tokenService;
        public MessageController(
            IMessageService messageService,
            TokenService tokenService,
            GesprachDbContext dbContext,
            ILogger<MessageController> logger
        ) : base(dbContext, logger)
        {
            _messageService = messageService;
            _tokenService = tokenService;
        }

        /// <summary>
        /// 發送聊天圖片/影片訊息（最多 10 個檔案）
        /// </summary>
        [Authorize]
        [HttpPost("send-files")]
        [Consumes("multipart/form-data")]
        public async Task<ResponseModel> SendFilesMessage([FromForm] SendImageMessageRequest request)
        {
            if (request.Files == null || request.Files.Count == 0)
                return new(ResponseCode.BAD_PARAMS, "檔案為空");

            if (request.Files.Count > 10)
                return new(ResponseCode.BAD_PARAMS, "最多只能上傳 10 個檔案");

            var userId = GetUserId().Value;
            var fileDataList = new List<(string FileName, string ContentType, byte[] Data)>();

            foreach (var file in request.Files)
            {
                if (file.Length == 0)
                    continue;

                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                var fileSizeMB = file.Length / (1024.0 * 1024.0);

                if (IsImage(ext) && fileSizeMB > 10)
                    return new(ResponseCode.FILE_SIZE_ERROR, $"圖片 {file.FileName} 大小超過 10MB");

                if (IsVideo(ext) && fileSizeMB > 100)
                    return new(ResponseCode.FILE_SIZE_ERROR, $"影片 {file.FileName} 大小超過 100MB");

                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                fileDataList.Add((file.FileName, file.ContentType, ms.ToArray()));
            }

            if (fileDataList.Count == 0)
                return new(ResponseCode.BAD_PARAMS, "沒有有效的檔案");

            return await _messageService.SendBundleMessageAsync(
                userId,
                request.RoomId,
                request.Remark,
                fileDataList,
                request.ReplyMessageId
            );
        }

        private bool IsImage(string extension) =>
            extension is ".png" or ".jpg" or ".jpeg" or ".gif";

        private bool IsVideo(string extension) =>
            extension is ".mp4" or ".mov" or ".avi" or ".mkv" or ".webm";

        /// <summary>
        /// 獲得已讀訊息錨點
        /// </summary>
        /// <param name="roomId"></param>
        /// <returns></returns>
        [Authorize]
        [HttpGet("getlastmessageanchor")]
        public async Task<IActionResult> GetRoomMemberReadStatus(int roomId)
        {
            var userId = GetUserId().Value;
            var result = await _messageService.GetRoomMemberReadStatusAsync(userId, roomId);

            if (result.Code != ResponseCode.SUCCESS)
            {
                return BadRequest(result);
            }

            return Ok(result.Data);
        }

        /// <summary>
        /// 置頂訊息列表
        /// </summary>
        /// <param name="roomId"></param>
        /// <returns></returns>
        [Authorize]
        [HttpGet("getpinned-messages")]
        public async Task<IActionResult> GetPinnedMessages(int roomId)
        {
            var userId = GetUserId().Value;
            var result = await _messageService.GetPinnedMessagesAsync(userId, roomId);

            if (result.Code != ResponseCode.SUCCESS)
            {
                return BadRequest(result);
            }

            return Ok(result.Data);
        }
    }
}
