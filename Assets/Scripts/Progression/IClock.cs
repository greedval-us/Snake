using System;

namespace SnakeWords
{
    public interface IClock
    {
        long UtcNowSeconds { get; }
    }

    public sealed class SystemClock : IClock
    {
        public long UtcNowSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
