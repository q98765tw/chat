using Gesprach.Data.Persistence;
using Gesprach.Services.Utility;
using Microsoft.EntityFrameworkCore;

namespace Gesprach.Services
{
    public class DataClearService
    {
        private readonly ILogger<DataClearService> _logger;
        private readonly GesprachDbContext _dbContext;
        private readonly FileService _fileService;
        public DataClearService(GesprachDbContext dbContext,
            ILogger<DataClearService> logger,
            FileService fileService)
        {
             _dbContext = dbContext;
            _logger = logger;
            _fileService = fileService;
        }

        public async Task ClearExpiredData() 
        { 
            await ClearExpiredFilesAsync();
            await ClearExpiredMessagesAsync();
        }

        private async Task ClearExpiredFilesAsync()
        {
            var threshold = DateTime.UtcNow.AddDays(-14);
            var expiredFiles = await _dbContext.Chatfiles
                .Where(f => f.LastModified < threshold)
                .ToListAsync();

            foreach (var file in expiredFiles)
            {
                try
                {
                    await _fileService.DeleteFileAsync(file.FileUrl);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete file: {FileName}", file.FileName);
                }
            }
            if (expiredFiles.Any())
            {
                _dbContext.Chatfiles.RemoveRange(expiredFiles);
                await _dbContext.SaveChangesAsync();
            }
        }

        private async Task ClearExpiredMessagesAsync()
        {
            var threshold = DateTime.UtcNow.AddDays(-14);
            var expiredMessages = _dbContext.Messages
                .Where(m => m.Create < threshold);
            if (await expiredMessages.AnyAsync())
            {
                _dbContext.Messages.RemoveRange(expiredMessages);
                await _dbContext.SaveChangesAsync();
            }
        }
    }
}
