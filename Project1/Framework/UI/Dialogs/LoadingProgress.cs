using Project1.Framework.Events;

class LoadingProgress : ChangeNotifier
{

    public void Advance()
    {
        this.CurrentTaskIndex++;
        this.Notify();
    }

    public void BeginTask(string label, int index, int count)
    {
        this.CurrentTask = label;
        this.CurrentTaskIndex = index;
        this.TaskCount = count;

        this.Notify();
    }

    public void Complete()
    {
        this.CurrentTaskIndex = this.TaskCount;
        this.Notify();
    }

    public string CurrentTask { get; private set; }
    public int CurrentTaskIndex { get; private set; }

    public float Percentage =>
        TaskCount == 0 ? 1f : CurrentTaskIndex / (float)TaskCount;
    public int TaskCount { get; private set; }
}
