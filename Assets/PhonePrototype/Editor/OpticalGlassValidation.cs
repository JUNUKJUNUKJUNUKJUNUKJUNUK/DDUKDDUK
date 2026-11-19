#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TteokBangatgan.Phone.EditorTools
{
    public static class OpticalGlassValidation
    {
        [MenuItem("떡방앗간/Liquid Glass/버튼 실험실 씬 생성")]
        public static void CreateLabScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            new GameObject("Liquid Glass Lab", typeof(LiquidGlassLab));
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/LiquidGlassLab.unity");
        }

        [MenuItem("떡방앗간/Liquid Glass/버튼 광학 검사")]
        public static void RunButtonTests()
        {
            var root = new GameObject("Lab QA",typeof(LiquidGlassLab));
            var lab = root.GetComponent<LiquidGlassLab>();
            lab.Initialize();
            var cameraGo=new GameObject("QA output camera",typeof(Camera));
            var camera=cameraGo.GetComponent<Camera>();
            var eventGo=new GameObject("QA events",typeof(EventSystem));
            try
            {
                Require(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline==null,"Built-in pipeline confirmed");
                var shader=Resources.Load<Shader>("UI/LiquidGlassOptical");
                Require(shader!=null && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"Optical shader supported and error-free");
                lab.Surface.RefractionStrength=0; lab.Surface.BlurRadius=0;lab.Surface.Refresh();
                var baseline=Render(lab.Canvas,lab.Backdrop,camera,"button-reference",1600,900);
                lab.Surface.RefractionStrength=32;lab.Surface.Refresh();
                var refracted=Render(lab.Canvas,lab.Backdrop,camera,"button-refraction",1600,900);
                double edge=Difference(baseline,refracted,new RectInt(300,354,1000,28));
                double center=Difference(baseline,refracted,new RectInt(500,410,600,90));
                Require(edge>.004,"Refraction changes actual background pixels at the edge: "+edge);
                Require(center<edge*.4,"Center remains less distorted than edge: "+center);
                lab.Surface.BlurRadius=16;lab.Surface.Refresh();
                var blurred=Render(lab.Canvas,lab.Backdrop,camera,"button-refraction-blur",1600,900);
                Require(Difference(refracted,blurred,new RectInt(320,365,900,180))>.01,"Blur independently changes background");
                lab.Surface.BlurRadius=0;lab.Surface.RefractionStrength=0;lab.Surface.Refresh();
                var clean=Render(lab.Canvas,lab.Backdrop,camera,"button-optics-off",1600,900);
                Require(Difference(baseline,clean,new RectInt(300,350,1000,200))<.002,"Independent controls return to reference");
                lab.Surface.RefractionStrength=32;lab.Surface.BlurRadius=5;lab.Surface.Refresh();
                var interaction=lab.TestButton.GetComponent<LiquidGlassInteractionController>();
                var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
                interaction.OnPointerDown(pointer);
                for(int i=0;i<18;i++) interaction.Tick(1f/60f);
                Require(interaction.State==LiquidGlassInteractionController.SurfaceState.Pressed && lab.Surface.Response>.8,"Pressed optical response");
                Render(lab.Canvas,lab.Backdrop,camera,"button-pressed",1600,900);
                interaction.OnPointerUp(pointer);
                interaction.Tick(1f/60f);
                Require(interaction.State==LiquidGlassInteractionController.SurfaceState.Released,"Release state");
                for(int i=0;i<90;i++) interaction.Tick(1f/60f);
                Require(Mathf.Abs(lab.Surface.Response)<.002,"Spring settles");
                ExecuteEvents.Execute(lab.TestButton.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
                Require(lab.ClickCount==1,"Existing keyboard submit invokes click exactly once");
                lab.TestButton.interactable=false;interaction.Tick(.016f);
                ExecuteEvents.Execute(lab.TestButton.gameObject,pointer,ExecuteEvents.pointerClickHandler);
                Require(lab.ClickCount==1 && lab.Surface.Response==-4,"Disabled button rejects click");
                Render(lab.Canvas,lab.Backdrop,camera,"button-disabled",1600,900);
                lab.TestButton.interactable=true;interaction.Tick(.016f);
                lab.Backdrop.QualityLevel=LiquidGlassBackdrop.Quality.Solid;
                Render(lab.Canvas,lab.Backdrop,camera,"button-solid-fallback",1600,900);
                Require(lab.Backdrop.TextureBytes==0,"Solid fallback releases optical render targets");
                lab.Backdrop.QualityLevel=LiquidGlassBackdrop.Quality.Full;
                var beforeMasks=Render(lab.Canvas,lab.Backdrop,camera,"mask-reference",1600,900);
                for(int maskType=0;maskType<2;maskType++)
                {
                    var holder=UiFactory.Panel(lab.Canvas.transform,"Mask QA "+maskType,Color.white);
                    var rt=holder.rectTransform;
                    rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.zero;
                    rt.anchoredPosition=new Vector2(maskType==0?40:1370,250);
                    rt.sizeDelta=new Vector2(150,80);
                    if(maskType==0) {holder.color=Color.clear;holder.gameObject.AddComponent<RectMask2D>();}
                    else holder.gameObject.AddComponent<Mask>().showMaskGraphic=false;
                    var glass=UiFactory.Panel(rt,"Clipped glass",PhoneTheme.Screen,true,25);
                    glass.rectTransform.anchorMin=glass.rectTransform.anchorMax=glass.rectTransform.pivot=Vector2.zero;
                    glass.rectTransform.sizeDelta=new Vector2(260,80);
                    LiquidGlassSurface.Attach(glass,25,.75f);
                }
                var afterMasks=Render(lab.Canvas,lab.Backdrop,camera,"button-mask-check",1600,900);
                Require(Difference(beforeMasks,afterMasks,new RectInt(210,260,50,50))<.002,"RectMask2D clips extended surface and shadow");
                Require(Difference(beforeMasks,afterMasks,new RectInt(1535,260,50,50))<.002,"Stencil Mask clips extended surface and shadow");
                Require(RenderTexture.active==null,"Capture restores previous render target");
                UnityEngine.Object.DestroyImmediate(beforeMasks);UnityEngine.Object.DestroyImmediate(afterMasks);
                Require(!ShaderUtil.ShaderHasError(shader),"No shader variant errors");
                Debug.Log($"[OpticalGlass] BUTTON PASS. Edge difference={edge:F5}, center={center:F5}. Independent blur/refraction, spring, submit, disabled verified.");
                UnityEngine.Object.DestroyImmediate(baseline);UnityEngine.Object.DestroyImmediate(refracted);
                UnityEngine.Object.DestroyImmediate(blurred);UnityEngine.Object.DestroyImmediate(clean);
            }
            finally
            {UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cameraGo);UnityEngine.Object.DestroyImmediate(eventGo);}
        }

        public static Texture2D Render(Canvas canvas,LiquidGlassBackdrop backdrop,Camera camera,string name,int w,int h)
        {
            var lab = canvas.GetComponentInParent<LiquidGlassLab>();
            if (lab != null) lab.RefreshReadout();
            var target=new RenderTexture(w,h,24);
            camera.targetTexture=target;
            camera.clearFlags=CameraClearFlags.SolidColor;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            Canvas.ForceUpdateCanvases();camera.Render();Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform);
            Canvas.ForceUpdateCanvases();
            backdrop.CaptureNow(canvas,w,h);
            camera.Render();
            RenderTexture.active=target;
            var image=new Texture2D(w,h,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
            RenderTexture.active=null;camera.targetTexture=null;
            Directory.CreateDirectory("Diagnostics/Optical");
            File.WriteAllBytes("Diagnostics/Optical/"+name+".png",image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(target);
            return image;
        }
        static double Difference(Texture2D a,Texture2D b,RectInt area)
        {
            double total=0;
            for(int y=area.yMin;y<area.yMax;y++) for(int x=area.xMin;x<area.xMax;x++)
            {var delta=a.GetPixel(x,y)-b.GetPixel(x,y);total+=(Math.Abs(delta.r)+Math.Abs(delta.g)+Math.Abs(delta.b))/3;}
            return total/(area.width*area.height);
        }
        static void Require(bool condition,string message){if(!condition)throw new Exception("[OpticalGlass] "+message);}
    }
}
#endif
