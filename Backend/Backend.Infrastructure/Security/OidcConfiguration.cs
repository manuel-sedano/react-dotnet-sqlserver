using Backend.Infrastructure.Constants;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Infrastructure.Security;

public sealed class OidcConfiguration
{
    private readonly OpenIdSetting _settings;

    public OidcConfiguration(OpenIdSetting settings)
    {
        _settings = settings;
    }

    public TokenValidationParameters Build()
    {
        return new TokenValidationParameters
        {
            ValidateIssuer   = true,
            ValidIssuer      = _settings.Authority,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            ValidateAudience = true,
            ValidAudiences   = new[] { _settings.Audience },
            ValidateLifetime = true,
            RoleClaimType    = _settings.RoleClaimType,
            ClockSkew        = TimeSpan.FromSeconds(30)
        };
    }
}
