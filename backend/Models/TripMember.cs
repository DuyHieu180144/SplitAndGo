using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SplitAndGo.API.Models;

[Table("trip_members")]
public class TripMember
{
    [Key]
    [Column("id")]
    [StringLength(36)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [Column("trip_id")]
    [StringLength(36)]
    public string TripId { get; set; } = string.Empty;

    [Column("user_id")]
    [StringLength(36)]
    public string? UserId { get; set; }

    [Column("guest_name")]
    [StringLength(100)]
    public string? GuestName { get; set; }

    [Required]
    [Column("member_type")]
    public MemberType MemberType { get; set; }

    [Column("invitation_email")]
    [StringLength(255)]
    public string? InvitationEmail { get; set; }

    [Required]
    [Column("invitation_status")]
    public InvitationStatus InvitationStatus { get; set; } = InvitationStatus.NONE;

    [Required]
    [Column("payment_status")]
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.UNPAID;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(TripId))]
    public Trip Trip { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    public ICollection<ExpenseMember> ExpenseAllocations { get; set; } = [];
    public PaymentRecord? PaymentRecord { get; set; }
}

public enum MemberType
{
    REGISTERED,
    GUEST
}

public enum InvitationStatus
{
    NONE,
    PENDING,
    ACCEPTED
}

public enum PaymentStatus
{
    UNPAID,
    PAID
}
