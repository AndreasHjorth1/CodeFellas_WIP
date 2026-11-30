using Prosjekt.Models.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Prosjekt.DataAccess.Repositories
{
    public interface IResourceRepository
    {
        /// <summary>
        /// Henter alle ressurser, uansett eier og tilgjengelighet.
        /// </summary>
        Task<IEnumerable<Resource>> GetAllAsync();

        Task<Resource?> GetByIdAsync(int id);

        /// <summary>
        /// Henter ressursene som eies av brukeren. Tom liste hvis brukeren ikke har noen.
        /// </summary>
        Task<IEnumerable<Resource>> GetByUserIdAsync(string userId);

        Task AddAsync(Resource resource);

        Task UpdateAsync(Resource resource);

        /// <summary>
        /// Sletter ressursen. Gjør ingenting hvis id-en ikke finnes.
        /// Tildelingene slettes ikke, så de må slettes med IAllocationRepository.DeleteByResourceAsync.
        /// </summary>
        Task DeleteAsync(int id);
    }
}
