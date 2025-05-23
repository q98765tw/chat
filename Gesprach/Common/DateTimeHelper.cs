namespace Gesprach.Common
{
    public class DateTimeHelper
    {
        public static DateTime PrunedUtcNow()
        {
            return DateTime.UtcNow.PruneToMilliseconds();
        }
    }
}
