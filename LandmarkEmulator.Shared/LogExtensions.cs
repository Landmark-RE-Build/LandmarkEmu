namespace LandmarkEmulator.Shared
{
    public static class LogExtensions
    {
        /// <summary>Runs <paramref name="action"/>; an exception is logged as <paramref name="failure"/> and does not escape.</summary>
        public static void Try(this ILogger log, Action action, string failure)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                log.Error(e, failure);
            }
        }
    }
}
