using System.ComponentModel.DataAnnotations;

namespace GSS.Domain.Entities;

public sealed class IdempotencyRequest
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string Key { get; set; } = null!;

    [Required]
    [MaxLength(64)]
    public string RequestHash { get; set; } = null!;

    public string? ResponseBody { get; set; }

    public int? StatusCode { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}