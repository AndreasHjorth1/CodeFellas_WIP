using Prosjekt.Models.Entities;

namespace Prosjekt.DataAccess.Repositories
{
    /// <summary>
    /// Varsler til brukere.
    /// </summary>
    public interface INotificationRepository
    {
        /// <summary>
        /// Henter varslene til brukeren, nyeste først.
        /// </summary>
        Task<IEnumerable<Notification>> GetByUserAsync(string userId);

        Task<int> CountUnreadAsync(string userId);

        Task AddAsync(Notification notification);

        Task MarkAllReadAsync(string userId);
    }
}