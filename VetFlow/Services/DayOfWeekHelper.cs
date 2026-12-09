using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetFlow.Services;

public static class DayOfWeekHelper
{
    private static readonly (DayOfWeek Day, string Name, int SortOrder)[] Days =
    [
        (DayOfWeek.Monday, "Pazartesi", 1),
        (DayOfWeek.Tuesday, "Salı", 2),
        (DayOfWeek.Wednesday, "Çarşamba", 3),
        (DayOfWeek.Thursday, "Perşembe", 4),
        (DayOfWeek.Friday, "Cuma", 5),
        (DayOfWeek.Saturday, "Cumartesi", 6),
        (DayOfWeek.Sunday, "Pazar", 7)
    ];

    public static string ToTurkishName(DayOfWeek day)
        => Days.FirstOrDefault(d => d.Day == day).Name ?? day.ToString();

    public static int GetSortOrder(DayOfWeek day)
        => Days.FirstOrDefault(d => d.Day == day).SortOrder;

    public static List<SelectListItem> GetSelectList(DayOfWeek? selected = null)
        => Days.Select(d => new SelectListItem
        {
            Value = ((int)d.Day).ToString(),
            Text = d.Name,
            Selected = selected.HasValue && selected.Value == d.Day
        }).ToList();
}
