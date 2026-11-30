using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.ViewModels.Account
{
    public sealed class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "E-post må fylles ut.")]
        [EmailAddress(ErrorMessage = "E-postadressen er ikke gyldig.")]
        [Display(Name = "E-post")]
        public string Email { get; init; } = string.Empty;
    }
}
