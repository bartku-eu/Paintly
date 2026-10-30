using System.Windows.Input;
namespace Paintly.ViewModels;
public sealed class AsyncCommand(Func<Task> action, Func<bool> enabled) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => enabled();
    public async void Execute(object? parameter) { if (CanExecute(parameter)) await action(); }
    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
