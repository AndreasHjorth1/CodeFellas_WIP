using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.ViewModels.Account
{
    public sealed class RegisterViewModel
    {
        [Required(ErrorMessage = "Fullt navn må fylles ut.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Navnet må være mellom 2 og 100 tegn.")]
        [RegularExpression(@"^ *[A-Za-zÀ-ÖØ-öø-ÿ][A-Za-zÀ-ÖØ-öø-ÿ '\-]*$", ErrorMessage = "Navnet kan bare inneholde bokstaver, mellomrom, bindestrek og apostrof.")]
        [Display(Name = "Fullt navn")]
        public string FullName { get; init; } = string.Empty;

        [Required(ErrorMessage = "E-post må fylles ut.")]
        [EmailAddress(ErrorMessage = "E-postadressen er ikke gyldig.")]
        [Display(Name = "E-post")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Telefonnummer må fylles ut.")]
        [RegularExpression(@"^ *\+?( *[0-9]){8,15} *$", ErrorMessage = "Telefonnummeret må være gyldig.")]
        [Display(Name = "Telefonnummer")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Passord må fylles ut.")]
        [DataType(DataType.Password)]
        [Display(Name = "Passord")]
        public string Password { get; init; } = string.Empty;

        [Required(ErrorMessage = "Du må bekrefte passordet.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Passordene er ikke like.")]
        [Display(Name = "Bekreft passord")]
        public string ConfirmPassword { get; init; } = string.Empty;
    }
}
