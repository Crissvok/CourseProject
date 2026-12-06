using System;
using System.Collections.Generic;
using System.Text;

namespace UserManagement.Data;

public class UserSession
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime LoginTime { get; set; } = DateTime.UtcNow;
    public string IpAddress { get; set; } = "127.0.0.1";
    public bool IsSuccess { get; set; }
}