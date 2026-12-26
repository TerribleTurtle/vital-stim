using System;
using System.Reflection;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using HarmonyLib;
using UnityEngine;

namespace VitalStim.Client;

/// <summary>
/// In-raid F12 Advanced self-test actions for standalone non-vital limb testing.
/// Has zero gameplay effect unless the player explicitly clicks an Advanced button.
/// </summary>
internal static class SelfTestHelper
{
    private static bool _changeHealthResolved;
    private static MethodInfo? _changeHealthMethod;
    private static Type? _damageInfoType;
    private static FieldInfo? _damageInfoTypeField;

    private static string _lastPlayerStatus = string.Empty;
    private static WeakReference<ActiveHealthController>? _lastRaidController;

    public static void ResetAllState()
    {
        _lastPlayerStatus = string.Empty;
        _lastRaidController = null;
        _changeHealthResolved = false;
        _changeHealthMethod = null;
        _damageInfoType = null;
        _damageInfoTypeField = null;
    }

    public static void DrawPlayerLimbBleedBlackButtons(ConfigEntryBase entry)
    {
        bool previousEnabled = GUI.enabled;
        bool verticalOpen = false;
        bool horizontalOpen = false;
        try
        {
            bool inRaid = TryGetRaidContext(out ActiveHealthController? playerHealth);
            ResetStaleStatusIfRaidChanged(playerHealth);
            string statusForPass = _lastPlayerStatus;

            GUILayout.BeginVertical();
            verticalOpen = true;
            GUILayout.BeginHorizontal();
            horizontalOpen = true;
            GUI.enabled = previousEnabled && inRaid;

            if (GUILayout.Button("Stomach", GUILayout.ExpandWidth(true)) && inRaid && playerHealth != null)
            {
                _lastPlayerStatus = BleedBlackPlayerPart(playerHealth, EBodyPart.Stomach);
            }

            if (GUILayout.Button("RightLeg", GUILayout.ExpandWidth(true)) && inRaid && playerHealth != null)
            {
                _lastPlayerStatus = BleedBlackPlayerPart(playerHealth, EBodyPart.RightLeg);
            }

            if (GUILayout.Button("LeftArm", GUILayout.ExpandWidth(true)) && inRaid && playerHealth != null)
            {
                _lastPlayerStatus = BleedBlackPlayerPart(playerHealth, EBodyPart.LeftArm);
            }

            GUI.enabled = previousEnabled;
            GUILayout.EndHorizontal();
            horizontalOpen = false;

            if (!inRaid)
            {
                GUILayout.Label("In-raid only (enter an alive raid to enable).");
            }
            else if (!string.IsNullOrEmpty(statusForPass))
            {
                GUILayout.Label(statusForPass);
            }

            GUILayout.EndVertical();
            verticalOpen = false;
        }
        catch (Exception ex)
        {
            VitalStimClientPlugin.PluginLog?.LogError($"[SelfTest] Failed to draw player limb bleed-black buttons: {ex}");
        }
        finally
        {
            GUI.enabled = previousEnabled;
            if (horizontalOpen)
            {
                GUILayout.EndHorizontal();
            }

            if (verticalOpen)
            {
                GUILayout.EndVertical();
            }
        }
    }

    private static void ResetStaleStatusIfRaidChanged(ActiveHealthController? currentController)
    {
        if (currentController == null)
        {
            _lastPlayerStatus = string.Empty;
            _lastRaidController = null;
            return;
        }

        if (_lastRaidController == null ||
            !_lastRaidController.TryGetTarget(out ActiveHealthController? previousController) ||
            !ReferenceEquals(previousController, currentController))
        {
            _lastPlayerStatus = string.Empty;
            _lastRaidController = new WeakReference<ActiveHealthController>(currentController);
        }
    }

    private static bool TryGetRaidContext(out ActiveHealthController? playerHealth)
    {
        playerHealth = null;

        if (!Singleton<GameWorld>.Instantiated)
        {
            return false;
        }

        GameWorld? world = Singleton<GameWorld>.Instance;
        if (world == null || string.Equals(world.GetType().Name, "HideoutGameWorld", StringComparison.Ordinal))
        {
            return false;
        }

        Player? player = world.MainPlayer;
        if (player == null || player is HideoutPlayer)
        {
            return false;
        }

        ActiveHealthController? health = player.ActiveHealthController;
        if (health == null || !health.IsAlive)
        {
            return false;
        }

        playerHealth = health;
        return true;
    }

    private static string BleedBlackPlayerPart(ActiveHealthController playerHealth, EBodyPart bodyPart)
    {
        if (playerHealth.IsBodyPartDestroyed(bodyPart))
        {
            string alreadyMsg = $"Player {bodyPart} is already blacked.";
            VitalStimClientPlugin.PluginLog?.LogInfo($"[SelfTest] {alreadyMsg}");
            return alreadyMsg;
        }

        ZeroBodyPartHealthForBleed(playerHealth, bodyPart);
        playerHealth.DestroyBodyPart(bodyPart, EDamageType.LightBleeding);

        ValueStruct afterHealth = playerHealth.GetBodyPartHealth(bodyPart, rounded: false);
        bool destroyed = playerHealth.IsBodyPartDestroyed(bodyPart);
        string msg =
            $"Player {bodyPart} bleed-blacked (HP {afterHealth.Current:0.#}/{afterHealth.Maximum:0.#}, Destroyed={destroyed}, Alive={playerHealth.IsAlive}).";
        VitalStimClientPlugin.PluginLog?.LogInfo($"[SelfTest] {msg}");
        return msg;
    }

    private static void ZeroBodyPartHealthForBleed(ActiveHealthController controller, EBodyPart bodyPart)
    {
        ValueStruct current = controller.GetBodyPartHealth(bodyPart, rounded: false);
        if (current.Current <= 0f)
        {
            return;
        }

        EnsureChangeHealthResolved();
        if (_changeHealthMethod == null || _damageInfoType == null)
        {
            return;
        }

        object? damageInfo = Activator.CreateInstance(_damageInfoType);
        if (damageInfo == null)
        {
            return;
        }

        if (_damageInfoTypeField != null)
        {
            _damageInfoTypeField.SetValue(damageInfo, EDamageType.LightBleeding);
        }

        _changeHealthMethod.Invoke(controller, new object[] { bodyPart, -current.Current, damageInfo });
    }

    private static void EnsureChangeHealthResolved()
    {
        if (_changeHealthResolved)
        {
            return;
        }

        _changeHealthResolved = true;

        foreach (MethodInfo method in typeof(ActiveHealthController).GetMethods(
                     BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (method.Name != nameof(ActiveHealthController.ChangeHealth))
            {
                continue;
            }

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length == 3 &&
                parameters[0].ParameterType == typeof(EBodyPart) &&
                parameters[1].ParameterType == typeof(float) &&
                parameters[2].ParameterType.IsValueType)
            {
                _changeHealthMethod = method;
                _damageInfoType = parameters[2].ParameterType;
                _damageInfoTypeField = AccessTools.Field(_damageInfoType, "DamageType");
                return;
            }
        }

        VitalStimClientPlugin.PluginLog?.LogWarning(
            "[SelfTest] Could not resolve ActiveHealthController.ChangeHealth; DestroyBodyPart will run without pre-zeroing HP.");
    }
}
