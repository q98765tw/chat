using Gesprach.Common.ViewModels;
using SixLabors.ImageSharp;

namespace Gesprach.Common
{
    public class FileFormatCheckHelper
    {
        public async Task<ResponseCode> ValidateUserImage(IFormFile file)
        {
            return await ValidateImage(file, 4);
        }
        public async Task<ResponseCode> ValidateProductImage(IFormFile file)
        {
            if (file == null)
            {
                return ResponseCode.FILE_UPLOAD_FAIL;
            }

            // 檢查檔案大小
            if (file.Length > 50 * 1024 * 1024)
            {
                return ResponseCode.FILE_SIZE_ERROR;
            }

            // 檢查副檔名
            if (Path.GetExtension(file.FileName).ToLower() != ".png" && Path.GetExtension(file.FileName).ToLower() != ".jpg")
            {
                return ResponseCode.FILE_FORMAT_ERROR;
            }
            return ResponseCode.SUCCESS;
        }
        private async Task<ResponseCode> ValidateImage(IFormFile file, int mb)
        {
            if (file == null)
            {
                return ResponseCode.FILE_UPLOAD_FAIL;
            }

            // 檢查檔案大小
            if (file.Length > mb * 1024 * 1024)
            {
                return ResponseCode.FILE_SIZE_ERROR;
            }

            // 檢查副檔名
            if (Path.GetExtension(file.FileName).ToLower() != ".png" && Path.GetExtension(file.FileName).ToLower() != ".jpg")
            {
                return ResponseCode.FILE_FORMAT_ERROR;
            }

            // 檢查圖片比例
            try
            {
                using (var stream = file.OpenReadStream())
                {
                    using (var rimage = await Image.LoadAsync(stream))
                    {
                        int width = rimage.Width;
                        int height = rimage.Height;

                        if (width != height)
                        {
                            return ResponseCode.FILE_ASPECT_RATIO_ERROR;
                        }
                    }
                }
            }
            catch
            {
                return ResponseCode.FILE_UPLOAD_FAIL;
            }

            return ResponseCode.SUCCESS;
        }
    }
}
