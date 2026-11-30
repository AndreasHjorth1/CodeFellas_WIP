using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Prosjekt.Utils;

namespace Prosjekt.Models.Entities
{
    public class Resource
    {
       
        public int Id { get; init; }

        [Required(ErrorMessage = "Ressursen må ha et navn")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// For kjøretøy står også skiltnummeret her, på formen [Reg.nr: ...].
        /// </summary>
        [MaxLength(4000)]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Er tilgjengelig for oppdrag")]
        public bool IsAvailable { get; set; } = true;

        [MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? SubCategory { get; set; }

        [MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Totalt antall. Hvor mange som er tildelt, regnes ut fra Allocations.
        /// </summary>
        public int Quantity { get; set; } = 1;

        public DateTime AvailableFrom { get; set; }

        public DateTime AvailableTo { get; set; }

        /// <summary>
        /// Tilgjengelighetsperioden er over. Da kan ressursen ikke tildeles flere behov.
        /// </summary>
        [NotMapped]
        public bool IsExpired => AvailableTo <= DateTime.UtcNow;

        public Coordinates Coords { get; set; }

        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

        /// <summary>
        /// Eieren av ressursen. Blir null hvis brukeren slettes.
        /// </summary>
        public string? UserId { get; init; }
    }
}