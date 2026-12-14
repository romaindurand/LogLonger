using System;
using LogLonger;

var first = new NotificationLifetime(10, NotificationLifetime.DefaultDuration);
var second = new NotificationLifetime(11, NotificationLifetime.DefaultDuration);
Equal("New notification", 1f, first.OpacityAt(10));
Equal("First notification still visible", 1f, first.OpacityAt(12));
Equal("Second notification still visible", 1f, second.OpacityAt(12));
Equal("First notification expires after four seconds", 0f, first.OpacityAt(14));
Equal("Second notification has its own timer", 1f, second.OpacityAt(14));
Equal("Second notification expires after four seconds", 0f, second.OpacityAt(15));
Equal("Fade before expiry", 0.5f, first.OpacityAt(13.825));

var shortNotification = new NotificationLifetime(1, 0.25f);
Equal("Custom duration", 1f, shortNotification.OpacityAt(1.125));
Equal("Short duration fade", 0.5f, shortNotification.OpacityAt(1.1875));
Equal("Custom expiry", 0f, shortNotification.OpacityAt(1.25));

foreach (float invalidDuration in new[] { 0f, -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
{
    var notification = new NotificationLifetime(0, invalidDuration);
    Equal($"Fallback for {invalidDuration}", 1f, notification.OpacityAt(3));
    Equal($"Fallback expiry for {invalidDuration}", 0f, notification.OpacityAt(4));
}

Console.WriteLine("Passed 20 notification timing checks.");

AssertEqual("Use the untranslated item key", "$item_wood", Notification.GetPickupKey("$msg_added $item_wood", 1));
AssertEqual("Ignore a skill notification", null, Notification.GetPickupKey("$msg_skillup $skill_axes: 2", 0));
AssertEqual("Ignore adding fuel to a station", null, Notification.GetPickupKey("$msg_added $item_wood", 0));
AssertEqual("Require an item name", null, Notification.GetPickupKey("$msg_added ", 1));

var firstWood = new Notification("Added Wood", "$item_wood", 10, 2, new NotificationLifetime(10, 4));
var stone = new Notification("Added Stone", "$item_stone", 20, 7, new NotificationLifetime(11, 4));
var moreWood = new Notification("Added Wood", "$item_wood", 10, 3, new NotificationLifetime(12, 4));

AssertEqual("A different item stays separate", false, firstWood.TryMergePickup(stone, 11, out _));
AssertEqual("Repeated pickups combine", true, firstWood.TryMergePickup(moreWood, 12, out var combined));
AssertEqual("Display the total count", "Added Wood x5", combined.DisplayText);
AssertEqual("Keep the refreshed notification when the original would expire", 1f, combined.Lifetime.OpacityAt(14));
AssertEqual("Expire after the refreshed duration", 0f, combined.Lifetime.OpacityAt(16));

var singleWood = new Notification("Added Wood", "$item_wood", 10, 1, new NotificationLifetime(12, 4));
AssertEqual("Pickups in the same frame combine", true, combined.TryMergePickup(singleWood, 12, out var sameFrame));
AssertEqual("A single pickup increments the running total", "Added Wood x6", sameFrame.DisplayText);
AssertEqual("An expired notification starts a new total", false, firstWood.TryMergePickup(moreWood, 14, out _));

var homonym = new Notification("Added Wood", "$item_otherwood", 10, 3, new NotificationLifetime(12, 4));
var variant = new Notification("Added Wood", "$item_wood", 11, 3, new NotificationLifetime(12, 4));
AssertEqual("Different item keys with the same translated name stay separate", false, firstWood.TryMergePickup(homonym, 12, out _));
AssertEqual("Different item icons stay separate", false, firstWood.TryMergePickup(variant, 12, out _));

var skill = new Notification("Skill improved", null, 30, 0, new NotificationLifetime(11, 4));
AssertEqual("Other notifications never combine", false, skill.TryMergePickup(skill, 12, out _));

var largeStack = new Notification("Added Wood", "$item_wood", 10, int.MaxValue, new NotificationLifetime(12, 4));
AssertEqual("Large quantities combine", true, largeStack.TryMergePickup(singleWood, 12, out var largeTotal));
AssertEqual("The total can exceed a single native stack count", "Added Wood x2147483648", largeTotal.DisplayText);

Console.WriteLine("Passed 17 pickup notification checks.");

static void Equal(string check, float expected, float actual)
{
    if (float.IsNaN(actual) || Math.Abs(expected - actual) > 0.0001f)
        throw new InvalidOperationException($"{check}: expected {expected}, got {actual}.");
}

static void AssertEqual<T>(string check, T expected, T actual)
{
    if (!object.Equals(expected, actual))
        throw new InvalidOperationException($"{check}: expected {expected}, got {actual}.");
}
