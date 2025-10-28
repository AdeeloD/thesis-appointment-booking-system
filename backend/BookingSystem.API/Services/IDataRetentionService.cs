namespace BookingSystem.API.Services
{
    public interface IDataRetentionService
    {
        Task CleanupOldDataAsync();
        Task CleanupExpiredExportRequestsAsync();
    }
}
