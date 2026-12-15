using System;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace LogLonger;

[BepInPlugin(Guid, "LogLonger", Version)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string Guid = "fr.romaindurand.loglonger";
    public const string Version = "1.1.1";

    private static Plugin instance;
    private readonly ConditionalWeakTable<object, string> pickupKeys = new ConditionalWeakTable<object, string>();
    private ConfigEntry<float> displayDuration;
    private Harmony harmony;
    private MessageHud hud;
    private NotificationStack stack;
    private MethodInfo peekMessage;
    private MethodInfo dequeueMessage;
    private FieldInfo messageText;
    private FieldInfo messageIcon;
    private FieldInfo messageAmount;

    private void Awake()
    {
        displayDuration = Config.Bind("Notifications", "DisplayDuration",
            NotificationLifetime.DefaultDuration,
            "How long each HUD notification stays visible, in seconds. Use a positive number.");

        var queueType = AccessTools.Field(typeof(MessageHud), "m_msgQeue").FieldType;
        var messageType = queueType.GetGenericArguments()[0];
        peekMessage = AccessTools.Method(queueType, "Peek");
        dequeueMessage = AccessTools.Method(queueType, "Dequeue");
        messageText = AccessTools.Field(messageType, "m_text");
        messageIcon = AccessTools.Field(messageType, "m_icon");
        messageAmount = AccessTools.Field(messageType, "m_amount");

        instance = this;
        harmony = new Harmony(Guid);
        harmony.PatchAll(typeof(Plugin).Assembly);
        Logger.LogInfo($"LogLonger {Version} loaded");
    }

    private void OnDestroy()
    {
        harmony?.UnpatchSelf();
        ReleaseStack();
        instance = null;
    }

    private void ReleaseStack()
    {
        stack?.Dispose();
        stack = null;
        hud = null;
    }

    private void UpdateNotifications(MessageHud messageHud, ICollection queue, ref float queueTimer)
    {
        if (!ReferenceEquals(hud, messageHud))
            ReleaseStack();

        if (queue.Count == 0 && stack == null)
            return;

        if (!messageHud.m_messageText || !messageHud.m_messageIcon)
            return;

        hud = messageHud;
        stack ??= new NotificationStack(hud.m_messageText, hud.m_messageIcon);

        double now = Time.unscaledTimeAsDouble;
        float duration = displayDuration.Value;
        while (queue.Count > 0)
        {
            object message = peekMessage.Invoke(queue, null);
            pickupKeys.TryGetValue(message, out string itemKey);
            var sprite = (Sprite)messageIcon.GetValue(message);
            var notification = new Notification((string)messageText.GetValue(message), itemKey,
                sprite ? sprite.GetInstanceID() : 0, (int)messageAmount.GetValue(message),
                new NotificationLifetime(now, duration));
            stack.Add(notification, sprite, now);
            dequeueMessage.Invoke(queue, null);
            // The biome popup waits for a pause in top-left notifications.
            queueTimer = 0f;
        }

        stack.Update(now);
    }

    [HarmonyPatch(typeof(MessageHud), nameof(MessageHud.ShowMessage))]
    private static class ShowMessagePatch
    {
        private static void Prefix(MessageHud __instance, ref MessageHud.MessageType type, string text, int amount,
            ICollection ___m_msgQeue, out (string ItemKey, int QueueLength) __state)
        {
            // Valheim sends the first level of a skill through the center notification.
            if (type == MessageHud.MessageType.Center && __instance.m_messageText && __instance.m_messageIcon
                && text != null && text.StartsWith("$msg_skillup ", StringComparison.Ordinal))
                type = MessageHud.MessageType.TopLeft;

            __state = type == MessageHud.MessageType.TopLeft
                ? (Notification.GetPickupKey(text, amount), ___m_msgQeue.Count)
                : default;
        }

        private static void Postfix(ICollection ___m_msgQeue, (string ItemKey, int QueueLength) __state)
        {
            if (__state.ItemKey == null || ___m_msgQeue.Count != __state.QueueLength + 1)
                return;

            // Associate the original item key with the newly queued, localized message.
            object queuedMessage = null;
            foreach (object message in ___m_msgQeue)
                queuedMessage = message;

            instance.pickupKeys.Add(queuedMessage, __state.ItemKey);
        }
    }

    [HarmonyPatch(typeof(MessageHud), "UpdateMessage")]
    private static class UpdateMessagePatch
    {
        private static void Prefix(MessageHud __instance, ICollection ___m_msgQeue, ref float ___m_msgQueueTimer)
        {
            // Drain the native queue after localization and logging. The original update still fades center messages.
            instance.UpdateNotifications(__instance, ___m_msgQeue, ref ___m_msgQueueTimer);
        }
    }

    [HarmonyPatch(typeof(MessageHud), "HideAll")]
    private static class HideAllPatch
    {
        private static void Postfix(MessageHud __instance)
        {
            if (ReferenceEquals(instance.hud, __instance))
                instance.stack.Clear();
        }
    }

    [HarmonyPatch(typeof(MessageHud), "OnDestroy")]
    private static class DestroyHudPatch
    {
        private static void Postfix(MessageHud __instance)
        {
            if (ReferenceEquals(instance.hud, __instance))
                instance.ReleaseStack();
        }
    }
}
