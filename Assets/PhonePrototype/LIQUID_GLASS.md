# Liquid Glass — Built-in uGUI

Unity 6000.3.28f1, Built-in pipeline, uGUI 2.0.0. The game uses Screen Space Overlay canvases. The Windows player is the validated target. Background and character illustrations are unchanged.

## Components

- `GlassBackdropSource`: opt-in background image/RawImage, optionally its visual descendants. Never mark a foreground text or glass container. `Animated` requests recapture every frame; otherwise call `Invalidate` when its content changes.
- `LiquidGlassBackdrop`: one offscreen camera, sharp texture, shared half/quarter-resolution separable Gaussian blur textures. The camera renders only a visual copy of marked sources. Original objects stay on their overlay canvas; their input and hierarchy are not moved. Capture restores the previously active render target, and glass/text never enter the capture tree.
- `LiquidGlassSurface`: Image mesh effect. Inspector exposes blur, refraction, edge thickness, highlight, tint color/opacity, corner radius, shadow and interaction response. One shared material; per-surface values travel in vertex channels, avoiding material instances per button. Standard uGUI stencil material variants still exist where masks require them.
- `LiquidGlassInteractionController`: existing Selectable/Button events remain responsible for clicks. This component controls only the optical/shape response (normal, hover, pressed, released, disabled, selected). A damped spring returns the surface without delaying input or warping its text.
- `LiquidGlass`: compatibility factory used by existing UI construction calls; it no longer uses GrabPass.

## Reuse

```csharp
var button = UiFactory.GlassButton(parent, "Continue", "계속", 28,
    PhoneTheme.Screen, PhoneTheme.TextPrimary, Continue, 36);
var surface = button.GetComponent<LiquidGlassSurface>();
surface.BlurRadius = 6;
surface.RefractionStrength = 22;
surface.TintOpacity = .25f;
surface.Refresh(); // after setting values from code; Inspector changes refresh automatically

GlassBackdropSource.Mark(backgroundImage, children: true);
shell.GlassBackdrop.Invalidate(activeCanvas);
```

For a manually created Image, use `LiquidGlassSurface.Attach(image, radius, tintOpacity)`. Add a Button before the first frame if it is interactive. Do not use Unity's `Shadow` mesh effect on the same Image; the glass shader draws its own soft outer shadow. Child text and icon glyphs use ordinary uGUI materials.

## Rendering and quality

1. Resolve the active canvas layout.
2. Mirror only marked Image/RawImage sources and their layout/mask ancestry into one offscreen camera canvas.
3. Render a sharp background. Generate two shared Gaussian blur levels using downsampling and separable passes.
4. Cache these textures until invalidated, animated, resized or quality changes.
5. Render the original overlay. Each glass quad uses a rounded superellipse field and analytic surface direction, an air/glass refraction vector, independent blur mixing, directional specular, Fresnel rim, internal rim and thickness shading.
6. Ordinary child labels/glyphs render above the glass, without refraction.

`Full`: full-size sharp capture, half/quarter blur. `Reduced`: half-size sharp capture and correspondingly smaller blur targets. `Solid`: releases the targets and bypasses optical sampling; this deliberately omits refraction, blur and specular. Shape, input and text still work. Change `QualityLevel` on the backdrop component in the Inspector.

Blur radius is an interpolation over two precomputed blur levels, not a separate full convolution per panel. The shader also provides material-wide refraction/blur/highlight multipliers and a reflection-light direction. Normally tune the surface Inspector instead of mutating the shared material.

## Validation

Editor menu: `떡방앗간 > Liquid Glass > 버튼 실험실 씬 생성` creates/opens `Assets/Scenes/LiquidGlassLab.unity`. Play to toggle refraction, blur, disabled state and solid fallback on a real grid backdrop. `버튼 광학 검사` renders comparison images under `Diagnostics/Optical`, checks edge-vs-center displacement, independent blur, spring release, submit/disabled behavior, RectMask2D and stencil Mask clipping, and render-target restoration.

The game scene remains `Assets/Scenes/PhonePrototype.unity`. The lab has its own bootstrap guard and is not part of the release build. Original dialogue, payment, unlock, save, audio and ending checks still use `StoryChecks.Run`.

## Scope and limitations

- This is a screen-space optical model, not Apple's proprietary material or a ray-traced physical glass volume.
- The capture backend supports this project's Image/RawImage backgrounds, masks, resolved RectTransforms and portrait shadows. It does not automatically capture arbitrary 3D renderers, particles, video, background text or custom UI graphics; extend the backend when those are introduced.
- Multiple surfaces share the same background plane. Glass-through-glass recursive refraction and arbitrary foreground-UI snapshots are not implemented. Layouts keep text outside the glass background plane.
- Button merging/separation animation is not implemented. Refraction does not use animated noise. URP/HDRP capture backends are not implemented; an SRP needs its own version-appropriate backend. In SRP the current backend explicitly uses the solid fallback.
- RectMask2D boundaries and stencil masks are validated. RectMask2D softness is not reproduced by the custom shader; it clips the boundary directly.
- Only Windows/D3D12 and the current hardware were measured. Steady-state static-scene timings do not establish a hardware-wide minimum specification or an animated-background performance guarantee.

## API references

The Overlay canvas needs its own capture arrangement because it renders without a normal scene camera: [Unity Canvas](https://docs.unity.cn/6000.0/Documentation/Manual/UICanvas.html). The isolated capture uses [Camera.targetTexture](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/camera/targettexture).

Measurements distinguish total CPU frame time, main-thread work and GPU frame time according to [Unity FrameTiming](https://docs.unity3d.com/cn/6000.0/ScriptReference/FrameTiming.html). GPU samples can be unavailable; zero samples must not be reported as zero GPU cost.
