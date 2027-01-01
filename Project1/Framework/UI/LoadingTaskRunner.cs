using System;
using System.Collections.Generic;
using System.Diagnostics;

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

        if (this.Tasks.Count > 0)
        {
            var firstTask = this.Tasks[0];

            this.Progress.BeginTask(
                //string.Format(firstTask.Label, 0, this.Tasks.Count),
                firstTask.Label,
                0,
                this.Tasks.Count);
        }
    }
    public bool Update()
    {
        if (this.WaitingForDraw)
            return false;

        if (this.CurrentTask >= this.Tasks.Count)
        {
            //Debug.WriteLine("[LOAD] All tasks finished");
            this.Progress.Complete();
            this.Callback?.Invoke();
            return true;
        }

        var task = this.Tasks[this.CurrentTask];

        //Debug.WriteLine($"[LOAD] Before action {this.CurrentTask}: {task.Label}");

        task.Action();

        //Debug.WriteLine($"[LOAD] After action {this.CurrentTask}: {task.Label}");

        this.CurrentTask++;

        if (this.CurrentTask < this.Tasks.Count)
        {
            var nextTask = this.Tasks[this.CurrentTask];

            //Debug.WriteLine($"[LOAD] Begin next task {this.CurrentTask}: {nextTask.Label}");

            this.Progress.BeginTask(
                nextTask.Label,
                this.CurrentTask,
                this.Tasks.Count);
        }

        this.WaitingForDraw = true;

        return false;
    }

    public void OnDraw()
    {
        //if (this.WaitingForDraw)
        //    Debug.WriteLine($"[LOAD] OnDraw: CurrentTask={this.CurrentTask}");

        this.WaitingForDraw = false;
    }
    //public bool Update()
    //{
    //    if (this.WaitingForDraw)
    //        return false;

    //    if (this.CurrentTask >= this.Tasks.Count)
    //    {
    //        this.Progress.Complete();
    //        this.Callback?.Invoke();
    //        return true;
    //    }

    //    var task = this.Tasks[this.CurrentTask];

    //    task.Action();

    //    this.CurrentTask++;
    //    //this.Progress.Advance();

    //    if (this.CurrentTask < this.Tasks.Count)
    //    {
    //        var nextTask = this.Tasks[this.CurrentTask];

    //        this.Progress.BeginTask(
    //            //string.Format(nextTask.Label, this.CurrentTask, this.Tasks.Count),
    //            nextTask.Label,
    //            this.CurrentTask,
    //            this.Tasks.Count);
    //    }

    //    this.WaitingForDraw = true;

    //    return false;
    //}

    //public void OnDraw()
    //{
    //    this.WaitingForDraw = false;
    //}
}
