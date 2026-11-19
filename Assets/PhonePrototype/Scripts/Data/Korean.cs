namespace TteokBangatgan.Phone
{
    /// <summary>받침 여부에 따라 은/는·과/와·을/를 조사를 붙이는 유틸.</summary>
    public static class Korean
    {
        static bool HasBatchim(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            char c = word[word.Length - 1];
            int code = c - 0xAC00;
            return code >= 0 && code <= 0xD7A3 && (code % 28) != 0;
        }

        public static string Wa(string name) => name + (HasBatchim(name) ? "과" : "와");
        public static string Eun(string name) => name + (HasBatchim(name) ? "은" : "는");
        public static string Eul(string name) => name + (HasBatchim(name) ? "을" : "를");
    }
}
