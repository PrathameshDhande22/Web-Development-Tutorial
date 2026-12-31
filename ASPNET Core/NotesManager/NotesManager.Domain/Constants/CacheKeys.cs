namespace NotesManager.Domain.Constants
{
    public static class CacheKeys
    {
        public const string RevokedSession = "revoked-session";

        public static string CreateKey(string key, string appendValue)
        {
            return $"{key}:{appendValue}";
        }
    }
}
