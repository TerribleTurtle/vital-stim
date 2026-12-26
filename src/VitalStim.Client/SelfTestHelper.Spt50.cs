using System;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using EFT.HealthSystem;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace VitalStim.Client;

/// <summary>
/// In-raid F12 Advanced self-test actions for standalone non-vital limb testing.
/// Has zero gameplay effect unless the player explicitly clicks an Advanced button.
/// </summary>
internal static class SelfTestHelper
{
    private static string _lastPlayerStatus = string.Empty;
    private static nint _lastRaidControllerPtr;
    private static Il2CppReferenceArray<GUILayoutOption>? _expandWidthOption;

    public static void ResetRaidState()
    {
        _lastPlayerStatus = string.Empty;
        _lastRaidControllerPtr = IntPtr.Zero;
    }

    public static void ResetAllState()
    {
        ResetRaidState();
        _expandWidthOption = null;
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

            Il2CppReferenceArray<GUILayoutOption> expandWidth = CreateExpandWidthOption();

            if (GUILayout.Button("Stomach", expandWidth) && inRaid && playerHealth != null)
            {
                _lastPlayerStatus = BleedBlackPlayerPart(playerHealth, EBodyPart.Stomach);
            }

            if (GUILayout.Button("RightLeg", expandWidth) && inRaid && playerHealth != null)
            {
                _lastPlayerStatus = BleedBlackPlayerPart(playerHealth, EBodyPart.RightLeg);
            }

            if (GUILayout.Button("LeftArm", expandWidth) && inRaid && playerHealth != null)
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

    private static Il2CppReferenceArray<GUILayoutOption> CreateExpandWidthOption()
    {
        if (_expandWidthOption == null || _expandWidthOption.WasCollected)
        {
            _expandWidthOption = new Il2CppReferenceArray<GUILayoutOption>(new[] { GUILayout.ExpandWidth(true) });
        }

        return _expandWidthOption;
    }

    private static void ResetStaleStatusIfRaidChanged(ActiveHealthController? currentController)
    {
        if (currentController == null || currentController.WasCollected || currentController.Pointer == IntPtr.Zero)
        {
            ResetRaidState();
            return;
        }

        if (_lastRaidControllerPtr != currentController.Pointer)
        {
            _lastPlayerStatus = string.Empty;
            _lastRaidControllerPtr = currentController.Pointer;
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
        if (world == null || world.TryCast<HideoutGameWorld>() != null)
        {
            return false;
        }

        Player? player = world.MainPlayer;
        if (player == null || player.TryCast<HideoutPlayer>() != null)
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

        ValueStruct current = playerHealth.GetBodyPartHealth(bodyPart, rounded: false);
        if (current.Current > 0f)
        {
            DamageInfo damageInfo = new()
            {
                DamageType = EDamageType.LightBleeding,
            };
            playerHealth.ChangeHealth(bodyPart, -current.Current, damageInfo);
        }

        playerHealth.DestroyBodyPart(bodyPart, EDamageType.LightBleeding);

        ValueStruct afterHealth = playerHealth.GetBodyPartHealth(bodyPart, rounded: false);
        bool destroyed = playerHealth.IsBodyPartDestroyed(bodyPart);
        string msg =
            $"Player {bodyPart} bleed-blacked (HP {afterHealth.Current:0.#}/{afterHealth.Maximum:0.#}, Destroyed={destroyed}, Alive={playerHealth.IsAlive}).";
        VitalStimClientPlugin.PluginLog?.LogInfo($"[SelfTest] {msg}");
        return msg;
    }
}
