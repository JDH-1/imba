namespace Messenger.Services
{
    public static class Session
    {
        public static int UserId { get; set; }
        public static string Token { get; set; } = "";
        public static string DisplayName { get; set; } = "";
        public static string Username { get; set; } = "";

        public static bool IsLoggedIn => UserId > 0 && !string.IsNullOrEmpty(Token);

        public static void Clear()
        {
            UserId = 0;
            Token = "";
            DisplayName = "";
            Username = "";
        }
    }
}
