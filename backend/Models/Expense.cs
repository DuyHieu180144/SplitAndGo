using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SplitAndGo.API.Models;

[Table("expenses")]
public class Expense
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
    [Column("name")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Column("total_amount", TypeName = "decimal(15,2)")]
    public decimal TotalAmount { get; set; }

    [Required]
    [Column("created_by")]
    [StringLength(36)]
    public string CreatedBy { get; set; } = string.Empty;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(TripId))]
    public Trip Trip { get; set; } = null!;

    [ForeignKey(nameof(CreatedBy))]
    public User Creator { get; set; } = null!;

    public ICollection<ExpenseMember> Members { get; set; } = [];
}
