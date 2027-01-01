using SQLite;

namespace GradeManagementSystem.Services;

[Table("AdministratorAccount")]
public sealed class LocalAccount
{
    [PrimaryKey]
    public int Id { get; set; } = 1;

    [MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Unique]
    [MaxLength(50)]
    public string NormalizedUsername { get; set; } = string.Empty;

    public byte[] PasswordSalt { get; set; } = [];

    public byte[] PasswordHash { get; set; } = [];

    public int PasswordHashIterations { get; set; }
}
