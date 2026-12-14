using System;

namespace LogLonger;

internal readonly struct Notification
{
    private const string PickupPrefix = "$msg_added ";
    private readonly string message;
    private readonly int iconId;
    internal readonly string ItemKey;
    internal readonly long Amount;
    internal readonly NotificationLifetime Lifetime;

    internal Notification(string message, string itemKey, int iconId, long amount, NotificationLifetime lifetime)
    {
        this.message = message;
        this.iconId = iconId;
        ItemKey = itemKey;
        Amount = amount;
        Lifetime = lifetime;
    }

    internal string DisplayText => Amount > 1 ? $"{message} x{Amount}" : message;

    internal static string GetPickupKey(string text, int amount)
    {
        if (amount <= 0 || text == null || text.Length <= PickupPrefix.Length
            || !text.StartsWith(PickupPrefix, StringComparison.Ordinal))
            return null;

        return text.Substring(PickupPrefix.Length);
    }

    internal bool TryMergePickup(Notification next, double now, out Notification merged)
    {
        if (ItemKey == null || ItemKey != next.ItemKey || iconId != next.iconId || Lifetime.OpacityAt(now) <= 0f)
        {
            merged = default;
            return false;
        }

        merged = new Notification(next.message, ItemKey, iconId, Amount + next.Amount, next.Lifetime);
        return true;
    }
}
