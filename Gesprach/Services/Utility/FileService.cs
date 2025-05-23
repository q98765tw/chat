using Gesprach.Common.ViewModels;

namespace Gesprach.Services.Utility
{
    public class FileService
    {
        private readonly ILogger<FileService> _logger;
        private readonly IWebHostEnvironment _webHostEnvironment;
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
    }
}
