using System;
namespace TTT.Gameplay.Lives
{
    public sealed class SystemUtcClock : IUtcClock
    {
        public long UtcNowSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
