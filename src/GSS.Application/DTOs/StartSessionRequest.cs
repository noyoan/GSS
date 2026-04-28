using System.ComponentModel.DataAnnotations;

namespace GSS.Application.DTOs;
public sealed record StartSessionRequest(
    [Required] [StringLength(50, MinimumLength = 1)] string PlayerId,
    [Required] [StringLength(50, MinimumLength = 1)] string GameId);
