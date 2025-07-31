using Gesprach.Common.ViewModels;
using Gesprach.Confrigurations;
using Gesprach.Controllers.Auth;
using Gesprach.Controllers.Base;
using Gesprach.Data.Persistence;
using Gesprach.Dtos.Reponse.Upload;
using Gesprach.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Mime;

namespace Gesprach.Controllers.File
{
    [Tags("上傳檔案")]
    [Route("api/file")]
    [Produces(MediaTypeNames.Application.Json)]
    [ApiController]
    public class FileController : WebController
    {
        public FileController(GesprachDbContext dbContext,ILogger<FileController> logger) : base(dbContext, logger) { }

        /// <summary>
        /// 需登入上傳圖片
        /// </summary>
        [HttpPost("upload")]
        [Authorize]
        public async Task<ResponseDataModel<UploadResponse>> UploadImage(IFormFile file, [FromQuery] int maxMb = 10)
        {
            return await UploadImageInternal(file, maxMb); // MB 限制
        }

        /// <summary>
        /// 不需登入上傳圖片(問題回饋，最大5MB)
        /// </summary>
        [HttpPost("upload-anonymous")]
        [AllowAnonymous]
        public async Task<ResponseDataModel<UploadResponse>> UploadImageAnonymous(IFormFile file)
        {
            return await UploadImageInternal(file, 5); // 5MB 限制
        }

        /// <summary>
        /// 共用上傳邏輯（限制檔案大小以 MB 為單位）
        /// </summary>
        private async Task<ResponseDataModel<UploadResponse>> UploadImageInternal(IFormFile file, int maxFileSizeMB)
        {
            if (file == null || file.Length == 0)
                return new(ResponseCode.FILE_NO_NAME);

            long maxBytes = maxFileSizeMB * 1024 * 1024;

            // 檢查大小
            if (file.Length > maxBytes)
                return new(ResponseCode.FILE_SIZE_EXCEEDED, $"檔案大小超過限制：{maxFileSizeMB}MB");

            // 副檔名檢查
            var allowedExtensions = new[] { ".png", ".jpg", ".jpeg" };
            var fileExtension = Path.GetExtension(file.FileName)?.ToLower();
            if (!allowedExtensions.Contains(fileExtension))
                return new(ResponseCode.FILE_FORMAT_NOT_ALLOWED);

            // 儲存目錄
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var uploadResponse = new UploadResponse
            {
                ImageUrl = uniqueFileName
            };

            return new ResponseDataModel<UploadResponse>(uploadResponse, ResponseCode.SUCCESS);
        }
    }
}
