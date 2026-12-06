using System;
using System.Collections.Generic;
using System.Text;

namespace UserManagement.Data;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    public int FailedLoginAttempts { get; set; } = 0;

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
}

