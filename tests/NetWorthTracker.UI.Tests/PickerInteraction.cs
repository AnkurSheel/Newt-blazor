using System.Globalization;

using Bunit;

using Microsoft.AspNetCore.Components;

using NetWorthTracker.UI.Components;

namespace NetWorthTracker.UI.Tests.TestHelpers;

internal static class PickerInteraction
{
    public static async Task ChangeMonthAsync<TComponent>(
        IRenderedComponent<TComponent> form,
        string label,
        DateOnly month
    ) where TComponent : class, IComponent
    {
        IRenderedComponent<MonthYearPicker> picker = Assert.Single(
            form.FindComponents<MonthYearPicker>(),
            picker => picker.Instance.Label == label);
        var input = picker.GetByRole("combobox");
        var formatted = month.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
        await input.ChangeAsync(new ChangeEventArgs { Value = formatted });
    }
}
