using Microsoft.AspNetCore.Identity;

namespace Prosjekt.Services
{
    /// <summary>
    /// Norske feilmeldinger fra Identity, f.eks. når passordet er for svakt eller e-posten er i bruk.
    /// Registreres i Program.cs. Uten denne viser registrering og tilbakestilling av passord engelske meldinger.
    /// </summary>
    public sealed class NorwegianIdentityErrorDescriber : IdentityErrorDescriber
    {
        public override IdentityError DefaultError() => Error(nameof(DefaultError), "Noe gikk galt. Prøv igjen.");
        public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "Brukeren ble endret av noen andre samtidig. Last inn siden og prøv igjen.");
        public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Feil passord.");
        public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "Lenken er ugyldig eller utløpt. Be om en ny lenke for å tilbakestille passordet.");
        public override IdentityError RecoveryCodeRedemptionFailed() => Error(nameof(RecoveryCodeRedemptionFailed), "Gjenopprettingskoden er ugyldig.");
        public override IdentityError LoginAlreadyAssociated() => Error(nameof(LoginAlreadyAssociated), "Denne innloggingen er allerede knyttet til en annen bruker.");
        public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "E-postadressen er ikke gyldig.");
        public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "E-postadressen er ikke gyldig.");

        /// <summary>
        /// Brukernavnet er e-posten, så denne og DuplicateEmail har samme tekst. AccountController viser den bare én gang.
        /// </summary>
        public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "E-postadressen er allerede i bruk.");
        public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "E-postadressen er allerede i bruk.");

        public override IdentityError InvalidRoleName(string? role) => Error(nameof(InvalidRoleName), "Rollen er ugyldig.");
        public override IdentityError DuplicateRoleName(string role) => Error(nameof(DuplicateRoleName), "Rollen finnes allerede.");
        public override IdentityError UserAlreadyHasPassword() => Error(nameof(UserAlreadyHasPassword), "Brukeren har allerede et passord.");
        public override IdentityError UserLockoutNotEnabled() => Error(nameof(UserLockoutNotEnabled), "Utestenging er ikke slått på for denne brukeren.");
        public override IdentityError UserAlreadyInRole(string role) => Error(nameof(UserAlreadyInRole), "Brukeren har allerede denne rollen.");
        public override IdentityError UserNotInRole(string role) => Error(nameof(UserNotInRole), "Brukeren har ikke denne rollen.");
        public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Passordet må ha minst {length} tegn.");
        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"Passordet må ha minst {uniqueChars} forskjellige tegn.");
        public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "Passordet må ha minst ett spesialtegn, f.eks. ! eller #.");
        public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "Passordet må ha minst ett tall (0–9).");
        public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "Passordet må ha minst én liten bokstav (a–z).");
        public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "Passordet må ha minst én stor bokstav (A–Z).");

        private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
    }
}
