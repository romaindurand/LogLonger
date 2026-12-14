using System;

namespace LogLonger;

internal readonly struct NotificationLifetime
{
    internal const float DefaultDuration = 4f;
    private readonly double startTime;
    private readonly double duration;

    internal NotificationLifetime(double startTime, float seconds)
    {
        this.startTime = startTime;
        duration = seconds > 0f && !float.IsInfinity(seconds) ? seconds : DefaultDuration;
    }

    internal float OpacityAt(double now)
    {
        double remaining = duration - (now - startTime);
        double fadeDuration = Math.Min(0.35, duration / 2);
        return (float)Math.Max(0, Math.Min(1, remaining / fadeDuration));
    }
}
