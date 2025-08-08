using Gesprach.Common.ViewModels;

namespace Gesprach.Services.Utility
{
    public class FileService
    {
        private readonly ILogger<FileService> _logger;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private Dictionary<string, string> allowedTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".pdf", "application/pdf" },
            { ".gif", "image/gif" },
            // 影片格式
            { ".mp4", "video/mp4" },
            { ".mov", "video/quicktime" },
            { ".avi", "video/x-msvideo" },
            { ".mkv", "video/x-matroska" },
            { ".webm", "video/webm" }
        };
        public FileService(ILogger<FileService> logger, IWebHostEnvironment webHostEnvironment)
        {
            _logger = logger;
            _webHostEnvironment = webHostEnvironment;
        }
        public async Task<(string FileName, ResponseCode StatusCode)> SaveUserFile(IFormFile file)
        {
            return await SaveFile(file, "Users");
        }
        public async Task<(string FileName, ResponseCode StatusCode)> SaveProductFile(IFormFile file)
        {
            return await SaveFile(file, "Products");
        }
        private async Task<(string FileName, ResponseCode StatusCode)> SaveFile(IFormFile file, string folder)
        {
            string fileName = $"{Guid.NewGuid()}{DateTime.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(file.FileName)}";
            string filePath = GetFilePath(folder, fileName);

            try
            {
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                return (fileName, ResponseCode.SUCCESS);
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "An error occurred while saving the file.");
                DeleteFile(filePath);
                return (null, ResponseCode.FILE_UPLOAD_FAIL);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred.");
                DeleteFile(filePath);
                return (null, ResponseCode.ERROR);
            }
        }
        public async Task<(string FileUrl, ResponseCode StatusCode)> SaveMessageFile(string fileName, string contentType, byte[] fileData)
        {
            try
            {
                // 1. 確保副檔名存在（若沒有就嘗試根據 contentType 補上）
                var extension = Path.GetExtension(fileName);
                if (string.IsNullOrWhiteSpace(extension))
                {
                    extension = allowedTypes.FirstOrDefault(kvp => kvp.Value == contentType).Key;
                    if (string.IsNullOrEmpty(extension))
                        return ("", ResponseCode.FILE_FORMAT_ERROR);

                    fileName += extension;
                }

                // 2. 驗證副檔名是否被允許，以及 contentType 是否相符
                if (!allowedTypes.TryGetValue(extension.ToLower(), out var expectedContentType) ||
                    !string.Equals(expectedContentType, contentType, StringComparison.OrdinalIgnoreCase))
                {
                    return ("", ResponseCode.FILE_FORMAT_ERROR);
                }

                // 3. 建立儲存路徑
                var uploadSubFolder = Path.Combine("uploads", "chatfiles");
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, uploadSubFolder);

                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                // 4. 建立唯一檔名，避免重複
                var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(fileName)}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                // 5. 寫入檔案
                await System.IO.File.WriteAllBytesAsync(filePath, fileData);

                // 6. 回傳給前端的網址
                var fileUrl = $"/uploads/chatfiles/{uniqueFileName}";

                return (fileUrl, ResponseCode.SUCCESS);
            }
            catch (Exception)
            {
                return ("", ResponseCode.FILE_UPLOAD_FAIL);
            }
        }
        private string GetFilePath(string folder, string fileName)
        {
            string filePath = string.Empty;
            if (!string.IsNullOrEmpty(_webHostEnvironment.WebRootPath))
            {
                filePath = Path.Combine(_webHostEnvironment.WebRootPath, folder, fileName);
            }
            else
            {
                filePath = Path.Combine(_webHostEnvironment.ContentRootPath, "publish", "wwwroot", folder, fileName);
            }

            return filePath;
        }
        public void DeleteUserFile(string fileName)
        {
            DeleteFile(GetFilePath("Users", fileName));
        }

        public void DeleteAdminFile(string fileName)
        {
            //舊頭貼上傳路徑
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            var filePath = Path.Combine(uploadsFolder, fileName);
            DeleteFile(filePath);
        }

        public void DeleteProductFile(string fileName)
        {
            DeleteFile(GetFilePath("Products", fileName));
        }
        private void DeleteFile(string filePath)
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        public async Task DeleteFileAsync(string fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl)) return;
            var filePath = Path.Combine(_webHostEnvironment.WebRootPath, fileUrl.TrimStart('/'));
            if (File.Exists(filePath))
            {
                try
                {
                    await Task.Run(() => File.Delete(filePath));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete file: {FilePath}", filePath);
                }
            }
        }
    }
}
