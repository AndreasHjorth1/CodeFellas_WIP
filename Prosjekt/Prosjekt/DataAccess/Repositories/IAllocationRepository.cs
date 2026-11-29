using Prosjekt.Models.Entities;

namespace Prosjekt.DataAccess.Repositories
{
    public interface IAllocationRepository
    {
        Task<IEnumerable<Allocation>> GetAllAsync();

        /// <summary>
        /// Henter tildelingene til behovet. Tom liste hvis det ikke har noen.
        /// </summary>
        Task<IEnumerable<Allocation>> GetByNeedAsync(int needId);

        /// <summary>
        /// Lagrer en ny tildeling. Sjekker ikke om ressursen har nok ledig,
        /// og oppdaterer ikke IsAvailable på ressursen. Det må den som kaller gjøre.
        /// </summary>
        Task AddAsync(Allocation allocation);

        /// <summary>
        /// Sletter tildelingen. Gjør ingenting hvis id-en ikke finnes.
        /// </summary>
        Task DeleteAsync(int id);

        Task DeleteByNeedAsync(int needId);

        Task DeleteByResourceAsync(int resourceId);
    }
}
