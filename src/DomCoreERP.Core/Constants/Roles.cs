namespace DomCoreERP.Core.Constants;

public static class Roles
{
    public const string SuperAdmin    = "SUPERADMIN";
    public const string CompanyAdmin  = "COMPANYADMIN";
    public const string Employee      = "EMPLOYEE";

    public static readonly string[] All = { SuperAdmin, CompanyAdmin, Employee };
}