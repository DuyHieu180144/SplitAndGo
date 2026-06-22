using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SplitAndGo.API.Models;

[Table("expense_members")]
public class ExpenseMember
{
    [Key]
    [Column("id")]
    [StringLength(36)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [Column("expense_id")]
    [StringLength(36)]
    public string ExpenseId { get; set; } = string.Empty;

    [Required]
    [Column("trip_member_id")]
    [StringLength(36)]
    public string TripMemberId { get; set; } = string.Empty;

    [Required]
    [Column("amount", TypeName = "decimal(15,2)")]
    public decimal Amount { get; set; } = 0;

    // Navigation properties
    [ForeignKey(nameof(ExpenseId))]
    public Expense Expense { get; set; } = null!;

    [ForeignKey(nameof(TripMemberId))]
    public TripMember TripMember { get; set; } = null!;
}
