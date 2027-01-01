using Microsoft.IdentityModel.Tokens;

namespace Conflumix.Api;

public static class SupabaseJwtPolicy
{
    public static TokenValidationParameters Create(string issuer,string audience) => new()
    {
        ValidateIssuer=true,ValidateIssuerSigningKey=true,RequireSignedTokens=true,ValidIssuer=issuer,
        ValidateAudience=true,ValidAudience=audience,ValidateLifetime=true,RequireExpirationTime=true,
        ClockSkew=TimeSpan.FromMinutes(1),NameClaimType="sub",RoleClaimType="role",
        ValidAlgorithms=[SecurityAlgorithms.EcdsaSha256,SecurityAlgorithms.RsaSha256],
    };
}
