namespace Hearthvale.World
{
    public interface IWorldRuntimeDebugView
    {
        bool TryValidateConfiguration(out string fieldName, out string message);

        void Initialize(WorldRuntimeSession session, DayNightCycle dayNightCycle);

        void Shutdown();

        void ShowInitializationFailure(string fieldName, string message);
    }
}