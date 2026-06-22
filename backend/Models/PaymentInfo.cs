using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SplitAndGo.API.Models;

[Table("payment_infos")]
public class PaymentInfo
{
    [Key]
    [Column("id")]
    [StringLength(36)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [Column("user_id")]
    [StringLength(36)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [Column("type")]
    public PaymentInfoType Type { get; set; }

    [Column("qr_image_url")]
    [StringLength(500)]
    public string? QrImageUrl { get; set; }

    [Column("bank_name")]
    [StringLength(100)]
    public string? BankName { get; set; }

    [Column("account_number")]
    [StringLength(50)]
    public string? AccountNumber { get; set; }

    [Column("account_holder")]
    [StringLength(100)]
    public string? AccountHolder { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;
}

public enum PaymentInfoType
{
    STATIC_QR,
    BANK_ACCOUNT
}
