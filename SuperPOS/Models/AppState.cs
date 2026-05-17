namespace SuperPOS.Models
{
    public static class AppState
    {
        public static User CurrentUser { get; set; }
        public static ShiftSession CurrentSession { get; set; }
    }
}