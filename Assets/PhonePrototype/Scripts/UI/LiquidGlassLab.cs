using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TteokBangatgan.Phone
{
    /// <summary>Isolated, interactive optical test scene; never added to the game scene.</summary>
    public sealed class LiquidGlassLab : MonoBehaviour
    {
        public LiquidGlassSurface Surface { get; private set; }
        public LiquidGlassBackdrop Backdrop { get; private set; }
        public Canvas Canvas { get; private set; }
        public Button TestButton { get; private set; }
        public int ClickCount { get; private set; }
        Text status;
        public void Initialize()
        {
            if (Canvas != null) return;
            var go = new GameObject("OpticalLabCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            Canvas = go.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 500;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = (RectTransform)go.transform;
            var background = UiFactory.Panel(root,"Background", PhoneTheme.Hex("#F7EDD8"));
            UiFactory.Stretch(background.rectTransform);
            GlassBackdropSource.Mark(background,true);
            for (int x=0;x<40;x++)
            {
                var stripe=UiFactory.Panel(background.transform,"Grid vertical",x%5==0 ? PhoneTheme.Hex("#41664B") : PhoneTheme.Hex("#CDA36A"));
                stripe.rectTransform.anchorMin=new Vector2(x/40f,0);
                stripe.rectTransform.anchorMax=new Vector2(x/40f,1);
                stripe.rectTransform.sizeDelta=new Vector2(x%5==0 ? 9 : 2,0);
            }
            for(int y=0;y<23;y++)
            {
                var stripe=UiFactory.Panel(background.transform,"Grid horizontal",PhoneTheme.Hex("#A55450"));
                stripe.rectTransform.anchorMin=new Vector2(0,y/22f);
                stripe.rectTransform.anchorMax=new Vector2(1,y/22f);
                stripe.rectTransform.sizeDelta=new Vector2(0,y%5==0?7:2);
            }
            var header=UiFactory.Panel(root,"Header",PhoneTheme.Hex("#4C3023"));
            Place(header.rectTransform,.04f,.79f,.96f,.96f);
            var title=UiFactory.Label(header.transform,"Title","LIQUID GLASS / OPTICAL LAB",38,PhoneTheme.ScreenAlt,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiFactory.Stretch(title.rectTransform,32,12,32,54);
            var info=UiFactory.Label(header.transform,"Info","실제 격자 배경 · 공유 캡처 · 굴절과 블러 독립 제어",23,PhoneTheme.ScreenAlt);
            UiFactory.Stretch(info.rectTransform,32,80,32,16);
            TestButton=UiFactory.Button(root,"OpticalTestButton","눌러서 반응 확인",32,PhoneTheme.Hex("#F7EDD8"),PhoneTheme.Hex("#4C3023"),()=>
            {ClickCount++; status.text="입력 확인  "+ClickCount+"회";},70);
            Place((RectTransform)TestButton.transform,.18f,.38f,.82f,.63f);
            TestButton.transition=Selectable.Transition.None;
            Surface=LiquidGlassSurface.Attach((Image)TestButton.targetGraphic,70,.12f);
            Surface.BlurRadius=0;
            Surface.RefractionStrength=32;
            Surface.EdgeThickness=38;
            Surface.HighlightIntensity=1;
            Surface.Refresh();
            status=UiFactory.Label(root,"Status","굴절 32  /  블러 0 — 가장자리의 격자 변형을 확인하세요",26,PhoneTheme.TextPrimary,TextAnchor.MiddleCenter);
            Place(status.rectTransform,.1f,.23f,.9f,.32f);
            AddControl(root,"굴절 켜기/끄기",.05f,()=>{Surface.RefractionStrength=Surface.RefractionStrength>0?0:32;Surface.Refresh();});
            AddControl(root,"블러 켜기/끄기",.28f,()=>{Surface.BlurRadius=Surface.BlurRadius>0?0:16;Surface.Refresh();});
            AddControl(root,"활성/비활성",.51f,()=>TestButton.interactable=!TestButton.interactable);
            AddControl(root,"경량 폴백",.74f,()=>{Backdrop.QualityLevel=Backdrop.QualityLevel==LiquidGlassBackdrop.Quality.Solid?LiquidGlassBackdrop.Quality.Full:LiquidGlassBackdrop.Quality.Solid;Backdrop.Invalidate();});
            Backdrop=gameObject.AddComponent<LiquidGlassBackdrop>();
            Backdrop.Invalidate(Canvas);
        }
        void Awake() { Initialize(); }
        void Update() { RefreshReadout(); }
        public void RefreshReadout()
        {
            if (status != null) status.text = $"굴절 {Surface.RefractionStrength:0}  /  블러 {Surface.BlurRadius:0}  ·  입력 {ClickCount}회";
        }
        void AddControl(RectTransform root,string name,float x,UnityEngine.Events.UnityAction action)
        {
            var button=UiFactory.Button(root,name,name,23,PhoneTheme.Hex("#4C3023"),PhoneTheme.ScreenAlt,action,28);
            Place((RectTransform)button.transform,x,.08f,x+.21f,.17f);
        }
        static void Place(RectTransform rect,float x,float y,float right,float top)
        {rect.anchorMin=new Vector2(x,y);rect.anchorMax=new Vector2(right,top);rect.offsetMin=rect.offsetMax=Vector2.zero;}
    }
}
