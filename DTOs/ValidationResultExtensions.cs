using FluentValidation.Results;

public static class ValidationResultExtensions
{
    public static Dictionary<string, string[]> ToErrorDictionary(this ValidationResult validationResult) =>
        validationResult.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).ToArray());
}
