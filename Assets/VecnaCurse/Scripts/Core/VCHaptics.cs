using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>Controller rumble on every connected XR controller. Does nothing without controllers.</summary>
public static class VCHaptics
{
    static readonly List<InputDevice> Devices = new List<InputDevice>();

    /// <summary>Sends one rumble pulse. amplitude is 0 to 1.</summary>
    public static void Pulse(float amplitude, float seconds)
    {
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, Devices);
        foreach (InputDevice device in Devices)
        {
            if (device.TryGetHapticCapabilities(out HapticCapabilities caps) && caps.supportsImpulse)
                device.SendHapticImpulse(0u, Mathf.Clamp01(amplitude), seconds);
        }
    }
}
