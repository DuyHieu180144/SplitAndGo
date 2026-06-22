using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SplitAndGo.API.Models;

[Table("users")]
public class User
{
    [Key]
    [Column("id")]
    [StringLength(36)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [Column("email")]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Column("google_id")]
    [StringLength(100)]
    public string GoogleId { get; set; } = string.Empty;

    [Required]
    [Column("display_name")]
    [StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    [Column("avatar_url")]
    [StringLength(500)]
    public string? AvatarUrl { get; set; }

    [Required]
    [Column("role")]
    public UserRole Role { get; set; } = UserRole.USER;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public PaymentInfo? PaymentInfo { get; set; }
    public ICollection<Trip> OwnedTrips { get; set; } = [];
    public ICollection<TripMember> TripMemberships { get; set; } = [];
    public ICollection<Expense> CreatedExpenses { get; set; } = [];
    public ICollection<PaymentRecord> ConfirmedPayments { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}

public enum UserRole
{
    USER,
    ADMIN
}
