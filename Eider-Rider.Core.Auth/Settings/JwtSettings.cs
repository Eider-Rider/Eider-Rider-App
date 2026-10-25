using System.ComponentModel.DataAnnotations;
using Eider_Rider.Core.Common.Interfaces;

namespace Eider_Rider.Core.Auth.Settings;

public class JwtSettings : IEiderRiderOptions
{
    public static string SectionName => "JwtSettings";
    
    [Required]
    public required string Key { get; init; }
    [Required]
    public required string Issuer { get; init; }
    [Required]
    public required string Audience { get; init; }
    [Required]
    public required int ExpirationMinutes { get; init; }
    [Required]
    public required string RefreshTokenExpiresInDays { get; init; }
}