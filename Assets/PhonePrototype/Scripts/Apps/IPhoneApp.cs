namespace TteokBangatgan.Phone
{
    /// <summary>핸드폰 안에서 실행되는 앱(메시지/데이트/설정 등).</summary>
    public interface IPhoneApp
    {
        string Title { get; }
        void Build(UnityEngine.RectTransform container, PhoneShell shell);
    }
}
