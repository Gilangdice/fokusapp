using System;
using FokusApp.Models;

namespace FokusApp.Services
{
    public static class UserSession
    {
        public static User? CurrentUser { get; private set; }
        public static int CurrentUserId => CurrentUser?.Id ?? 0;
        public static string Username => CurrentUser?.Username ?? "guest";
        public static string DisplayName => CurrentUser?.DisplayName ?? "Tamu";
        public static string LoginMethod => CurrentUser?.LoginMethod ?? "none";
        public static bool IsAuthenticated => CurrentUser != null && CurrentUser.Id > 0;

        public static event Action? SessionChanged;

        public static void SetUser(User user)
        {
            CurrentUser = user;
            SessionChanged?.Invoke();
        }

        public static void Clear()
        {
            CurrentUser = null;
            SessionChanged?.Invoke();
        }
    }
}