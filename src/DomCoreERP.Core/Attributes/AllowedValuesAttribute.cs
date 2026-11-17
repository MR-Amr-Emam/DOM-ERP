using System.ComponentModel.DataAnnotations;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class AllowedValuesAttribute : ValidationAttribute
{
    private readonly string[] _allowedValues;

    public AllowedValuesAttribute(params string[] allowedValues)
    {
        _allowedValues = allowedValues;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null) 
            return ValidationResult.Success; // Let [Required] handle null checks

        if (value is string strValue && _allowedValues.Contains(strValue.ToUpperInvariant()))
            return ValidationResult.Success;

        return new ValidationResult(
            ErrorMessage ?? $"The field {validationContext.DisplayName} must be one of: {string.Join(", ", _allowedValues)}."
        );
    }
}