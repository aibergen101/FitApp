using FitApp.Models;

namespace FitApp.Services;

/// <summary>Holds the user who is logged in.</summary>
public static class Session
{
    public static User? User { get; set; }
    public static int UserId => User?.Id ?? 0;
}
