using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.ViewModels.Account
{
    public sealed class ResetPasswordViewModel
    {
        [Required(ErrorMessage = "E-post må fylles ut.")]
        [EmailAddress(ErrorMessage = "E-postadressen er ikke gyldig.")]
        [Display(Name = "E-post")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Passord må fylles ut.")]
        [DataType(DataType.Password)]
        [Display(Name = "Passord")]
        public string Password { get; init; } = string.Empty;

        [Required(ErrorMessage = "Du må bekrefte passordet.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Passordene er ikke like.")]
        [Display(Name = "Bekreft passord")]
        public string ConfirmPassword { get; init; } = string.Empty;

        [Required(ErrorMessage = "Tilbakestillingskoden mangler. Bruk lenken du fikk tilsendt.")]
        public string Code { get; init; } = string.Empty;
    }
}
