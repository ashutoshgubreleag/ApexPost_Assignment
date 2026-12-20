using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>Shared state for every screen: IsBusy while an API call runs, and a message the user can read when it fails.</summary>
public abstract class ViewModelBase : ObservableObject
{
    private bool _isBusy;
    private string _errorMessage = string.Empty;
    private bool _canRetry;

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnBusyChanged();
            }
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        protected set
        {
            if (SetProperty(ref _errorMessage, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>True after a "can't reach the server" failure: the screen then offers a Retry button.</summary>
    public bool CanRetry
    {
        get => _canRetry;
        private set => SetProperty(ref _canRetry, value);
    }

    /// <summary>Runs one API operation with IsBusy set. ApiProblems become a readable ErrorMessage; nothing is thrown at the UI.</summary>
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
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Builds an AsyncRelayCommand that runs through <see cref="RunAsync"/>; unexpected exceptions get a generic message instead of a crash.</summary>
    protected AsyncRelayCommand Command(Func<Task> work, Func<bool>? canExecute = null) =>
        new(() => RunAsync(work), canExecute, _ => ErrorMessage = "Something unexpected went wrong. Please try again.");

    /// <summary>Screens override this to react to a specific failure (field errors, wrong password).</summary>
    protected virtual void OnProblem(ApiProblem problem)
    {
    }

    /// <summary>Screens override this to RaiseCanExecuteChanged on commands that depend on IsBusy.</summary>
    protected virtual void OnBusyChanged()
    {
    }
}
