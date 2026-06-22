using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SplitAndGo.API.Models;

[Table("payment_records")]
public class PaymentRecord
{
    [Key]
    [Column("id")]
    [StringLength(36)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [Column("trip_id")]
    [StringLength(36)]
    public string TripId { get; set; } = string.Empty;

    [Required]
    [Column("trip_member_id")]
    [StringLength(36)]
    public string TripMemberId { get; set; } = string.Empty;

    [Required]
    [Column("confirmed_by")]
    [StringLength(36)]
    public string ConfirmedBy { get; set; } = string.Empty;

    [Column("confirmed_at")]
    public DateTime ConfirmedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(TripId))]
    public Trip Trip { get; set; } = null!;

    [ForeignKey(nameof(TripMemberId))]
    public TripMember TripMember { get; set; } = null!;

    [ForeignKey(nameof(ConfirmedBy))]
    public User ConfirmedByUser { get; set; } = null!;
}
