using Prosjekt.Models.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Prosjekt.DataAccess.Repositories
{
    public interface INeedRepository
    {
        /// <summary>
        /// Henter alle behov, også løste.
        /// </summary>
        Task<IEnumerable<Need>> GetAllAsync();

        Task<Need?> GetByIdAsync(int id);

        /// <summary>
        /// Lagrer et nytt behov og logger det i revisjonsloggen, i samme transaksjon.
        /// </summary>
        Task AddAsync(Need need);

        /// <summary>
        /// Lagrer endringene på et eksisterende behov. En statusendring logges med gammel og ny verdi.
        /// Kaster InvalidOperationException hvis behovet ikke finnes.
        /// </summary>
        Task UpdateAsync(Need need);

        /// <summary>
        /// Sletter behovet og logger det. Gjør ingenting hvis id-en ikke finnes.
        /// Tildelingene slettes ikke, så de må slettes med IAllocationRepository.DeleteByNeedAsync.
        /// </summary>
        Task DeleteAsync(int id);
    }
}
