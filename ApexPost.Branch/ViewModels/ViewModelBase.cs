using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.ViewModels;

/// <summary>Shared state for every screen: IsBusy while an API call runs, and a message the user can read when it fails.</summary>
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; protected set; } = string.Empty;

    /// <summary>True after a "can't reach the server" failure: the screen then offers a Retry button.</summary>
    [ObservableProperty]
    public partial bool CanRetry { get; private set; }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    partial void OnIsBusyChanged(bool value) => OnBusyChanged();

    /// <summary>
    /// Runs one API operation with IsBusy set. Failures become a readable ErrorMessage and nothing is thrown at the UI:
    /// an exception that escaped a command would end the app.
    /// </summary>
    protected async Task RunAsync(Func<Task> work)
    {
        IsBusy = true;
        ErrorMessage = string.Empty;
        CanRetry = false;
        try
        {
            await work();
        }
        catch (ApiProblem problem)
        {
            ErrorMessage = ApiErrorMapper.Describe(problem);
            CanRetry = problem.IsNetwork;
            OnProblem(problem);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            ErrorMessage = "Something unexpected went wrong. Please try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Screens override this to react to a specific failure (field errors, wrong password).</summary>
    protected virtual void OnProblem(ApiProblem problem)
    {
    }

    /// <summary>Screens override this to re-check commands that depend on IsBusy.</summary>
    protected virtual void OnBusyChanged()
    {
    }
}
