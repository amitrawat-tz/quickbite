namespace QuickBite.Api.Common;

internal static partial class ApiLog
{
    [LoggerMessage(EventId = 1000, Level = LogLevel.Error, Message = "Unhandled exception while processing {Method} {Path}")]
    public static partial void UnexpectedError(this ILogger logger, Exception exception, string method, string path);
}
