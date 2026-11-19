using UnityEngine;

namespace TteokBangatgan.Phone
{
    /// <summary>Opt-in visual source. Never put this on a glass surface or an input/text container.</summary>
    public sealed class GlassBackdropSource : MonoBehaviour
    {
        public bool IncludeChildren;
        [Tooltip("Enable for animated backgrounds; static sources are captured only after invalidation.")]
        public bool Animated;

        public static void Mark(Component component, bool children = false)
        {
            var source = component.GetComponent<GlassBackdropSource>() ?? component.gameObject.AddComponent<GlassBackdropSource>();
            source.IncludeChildren = children;
        }
    }
}
