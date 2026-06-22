using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SplitAndGo.API.Models;

[Table("trips")]
public class Trip
{
    [Key]
    [Column("id")]
    [StringLength(36)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [Column("owner_id")]
    [StringLength(36)]
    public string OwnerId { get; set; } = string.Empty;

    [Required]
    [Column("name")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Column("cover_image_url")]
    [StringLength(500)]
    public string? CoverImageUrl { get; set; }

    [Required]
    [Column("status")]
    public TripStatus Status { get; set; } = TripStatus.ACTIVE;

    [Column("settled_at")]
    public DateTime? SettledAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(OwnerId))]
    public User Owner { get; set; } = null!;

    public ICollection<TripMember> Members { get; set; } = [];
    public ICollection<Expense> Expenses { get; set; } = [];
    public ICollection<PaymentRecord> PaymentRecords { get; set; } = [];
}

public enum TripStatus
{
    ACTIVE,
    SETTLED
}
