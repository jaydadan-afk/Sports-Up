using Microsoft.AspNetCore.Components;
using SportsUp.Services;
using SportsUp.Services.Interfaces;

namespace SportsUp.Components.Pages.StudentDash;

/// <summary>
/// Base class for every student page (set in this folder's _Imports.razor).
/// It checks the login, then calls LoadAsync() so each page only loads its own data.
/// </summary>
public abstract class StudentPageBase : ComponentBase
{
    [Inject] protected AppSession Session { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;
    [Inject] protected IStudentPortalService Portal { get; set; } = default!;
    [Inject] protected ILogger<StudentPageBase> Log { get; set; } = default!;

    protected bool Loading { get; set; } = true;
    protected string? Error { get; set; }
    protected int StudentId => Session.StudentId;

    protected override async Task OnInitializedAsync()
    {
        await Session.InitAsync();

        if (!Session.IsStudent)
        {
            Nav.NavigateTo("/login");
            return;
        }

        try
        {
            await LoadAsync();
        }
        catch (Exception ex)
        {
            Log.LogError(ex, "Could not load the student page.");
            Error = "Could not load your data. Check the database connection and that Database/SportsUp.sql was run.";
        }
        finally
        {
            Loading = false;
        }
    }

    /// <summary>Override to load the page's data.</summary>
    protected virtual Task LoadAsync() => Task.CompletedTask;
}
