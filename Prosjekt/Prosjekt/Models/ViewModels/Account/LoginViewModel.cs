using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.ViewModels.Account
{
    public sealed class LoginViewModel
    {
        [Required(ErrorMessage = "E-post må fylles ut.")]
        [EmailAddress(ErrorMessage = "E-postadressen er ikke gyldig.")]
        [Display(Name = "E-post")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Passord må fylles ut.")]
        [DataType(DataType.Password)]
        [Display(Name = "Passord")]
        public string Password { get; init; } = string.Empty;

        [Display(Name = "Husk meg")]
        public bool RememberMe { get; init; }

        public string? ReturnUrl { get; init; }
    }
}
