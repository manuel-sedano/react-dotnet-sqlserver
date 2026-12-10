namespace Backend.Api.Constants;

public static class ConfigurationKeys
{
    public static class OpenId
    {
        public const string Section = "OpenId";
        public const string Authority = "OpenId:Authority";
        public const string Audience = "OpenId:Audience";
        public const string ValidIssuer = "OpenId:ValidIssuer";
        public const string RoleClaimType = "OpenId:RoleClaimType";
    }

    public static class ConnectionStrings
    {
        public const string DefaultConnection = "ConnectionStrings:DefaultConnection";
    }

    public static class Serilog
    {
        public const string Section = "Serilog";
    }
}
