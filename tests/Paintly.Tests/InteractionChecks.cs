using Paintly.Services;
using Paintly.ViewModels;
using SkiaSharp;
static class InteractionChecks
{
    public static async Task RunAsync()
    {
        using var vm=new MainViewModel(new Dialogs());
        bool publishedBusy=false;
        vm.PropertyChanged+=(_,e)=> { if(e.PropertyName==nameof(MainViewModel.IsBusy) && vm.IsBusy) publishedBusy=true; };
        var entered=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var commit=vm.EditFromToolAsync(()=> { entered.SetResult(); release.Task.GetAwaiter().GetResult(); vm.Engine.Begin(new(20,20),8,SKColors.Red,255); vm.Engine.Commit(); });
        await entered.Task;
        bool secondEdit=false;
        await vm.EditFromToolAsync(()=>secondEdit=true);
        if(secondEdit || !vm.IsBusy || vm.SaveCommand.CanExecute(null)) throw new Exception("Concurrent document operation was allowed.");
        release.SetResult(); await commit;
        if(publishedBusy || vm.IsBusy || !vm.IsDirty || !vm.UndoCommand.CanExecute(null)) throw new Exception("Stroke commit changed global busy appearance or lost history.");
        Console.WriteLine("PASS stroke commit serializes edits without publishing a global dimming state");
    }
    sealed class Dialogs : IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync()=>Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync()=>Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name)=>Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync()=>Task.FromResult(SaveDecision.Cancel);
        public Task ShowErrorAsync(string message)=>Task.CompletedTask;
    }
}
