using System;
using System.Collections.Generic;

class LoadingTaskRunner
{
    readonly IReadOnlyList<(string Label, Action Action)> Tasks;
    readonly LoadingProgress Progress;
    readonly Action Callback;

    int CurrentTask;
    bool WaitingForDraw = true;

    public LoadingTaskRunner(
        IReadOnlyList<(string Label, Action Action)> tasks,
        LoadingProgress progress,
        Action callback)
    {
        this.Tasks = tasks;
        this.Progress = progress;
        this.Callback = callback;
    }

    public bool Update()
    {
        if (this.WaitingForDraw)
            return false;

        if (this.CurrentTask >= this.Tasks.Count)
        {
            this.Progress.Complete();
            this.Callback?.Invoke();
            return true;
        }

        var task = this.Tasks[this.CurrentTask];

        this.Progress.BeginTask(
            string.Format(task.Label, this.CurrentTask, this.Tasks.Count),
            this.CurrentTask,
            this.Tasks.Count);

        task.Action();

        this.CurrentTask++;
        this.Progress.Advance();
        this.WaitingForDraw = true;

        return false;
    }

    public void OnDraw()
    {
        this.WaitingForDraw = false;
    }
}
