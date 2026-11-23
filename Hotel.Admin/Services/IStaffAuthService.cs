using Hotel.Core;

namespace Hotel.Admin.Services;

public class StaffLoginResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public AppUser? User { get; set; }
    public string? RoleName { get; set; }
    public bool IsAdmin => RoleName == "Admin";

    public static StaffLoginResult Succeeded(AppUser user, string roleName) => new()
    {
        Success = true,
        User = user,
        RoleName = roleName
    };

    public static StaffLoginResult Failed(string message) => new()
    {
        Success = false,
        ErrorMessage = message
    };
}

public interface IStaffAuthService
{
    AppUser? CurrentStaff { get; }
    string? CurrentRole { get; }
    bool IsAdmin { get; }
    Task<StaffLoginResult> LoginAsync(string email, string password);
    void Logout();
}
