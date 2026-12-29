using FitApp.Models;

namespace FitApp.Services;

public static class Session
{
    public static User? User { get; set; }
    public static int UserId => User?.Id ?? 0;
}
