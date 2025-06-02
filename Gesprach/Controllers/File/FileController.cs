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
        /// 上傳檔案
        /// </summary>
        /// <param name="file">限制只能png jpg 小於4MB</param>
        /// <returns></returns>
        [HttpPost("upload")]
        [Authorize]
        public async Task<ResponseDataModel<UploadResponse>> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return new(ResponseCode.FILE_NO_NAME);

            // 檢查檔案大小，最大 4MB
            if (file.Length > 4 * 1024 * 1024) // 4MB
            {
                return new(ResponseCode.FILE_SIZE_EXCEEDED);
            }

            // 檢查檔案格式，只允許 PNG 和 JPG
            var allowedExtensions = new[] { ".png", ".jpg", ".jpeg" };
            var fileExtension = Path.GetExtension(file.FileName)?.ToLower();
            if (!allowedExtensions.Contains(fileExtension))
            {
                return new(ResponseCode.FILE_FORMAT_NOT_ALLOWED);
            }

            // 確保目錄存在
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // 產生唯一檔名，避免覆蓋
            var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            // 儲存檔案
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // 回傳可存取的 URL
            //var fileUrl = $"{Request.Scheme}://{Request.Host}/uploads/{uniqueFileName}";
            UploadResponse uploadResponse = new UploadResponse()
            {
                ImageUrl = uniqueFileName,
            };

            // 回傳 ResponseDataModel，包含狀態碼及回應資料
            return new ResponseDataModel<UploadResponse>(uploadResponse, ResponseCode.SUCCESS);
        }
    }
}
