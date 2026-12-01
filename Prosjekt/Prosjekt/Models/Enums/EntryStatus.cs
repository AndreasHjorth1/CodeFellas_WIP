using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.Enums;

public enum EntryStatus
{
    [Display(Name = "Ny")] New = 0,
    [Display(Name = "Vurderes")] UnderReview,
    [Display(Name = "Tildelt")] Assigned,
    [Display(Name = "Løst")] Resolved
}

public static class EntryStatusFlow
{
    public static bool CanMove(EntryStatus from, EntryStatus to) => Math.Abs((int)to - (int)from) <= 1;

    public static EntryStatus? Next(EntryStatus s) => s == EntryStatus.Resolved ? null : s + 1;
}