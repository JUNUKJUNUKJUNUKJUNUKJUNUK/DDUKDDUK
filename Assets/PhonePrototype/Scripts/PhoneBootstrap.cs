using UnityEngine;
using UnityEngine.EventSystems;

namespace TteokBangatgan.Phone
{
    public static class PhoneBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            if (Object.FindFirstObjectByType<LiquidGlassLab>() != null) return;

            var shell = Object.FindFirstObjectByType<PhoneShell>();
            if (shell == null)
                shell = new GameObject("PhoneShell", typeof(PhoneShell)).GetComponent<PhoneShell>();

            if (Object.FindFirstObjectByType<AudioListener>() == null)
            {
                var camera = Camera.main;
                (camera != null ? camera.gameObject : shell.gameObject).AddComponent<AudioListener>();
            }
        }
    }
}
