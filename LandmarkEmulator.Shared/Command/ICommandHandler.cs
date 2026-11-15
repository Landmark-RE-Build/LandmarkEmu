namespace LandmarkEmulator.Shared.Command
{
    public interface ICommandHandler
    {
        void Invoke(string command);
    }
}
