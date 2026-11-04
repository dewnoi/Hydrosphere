namespace Hydrosphere.Utility
{
    // Level or City-building (Free play)
    public enum SessionType
    {
        Level,
        FreePlay
    }

    public static class GameSession
    {
        public static SessionType Type { get; set; } = SessionType.Level;
    }
}
