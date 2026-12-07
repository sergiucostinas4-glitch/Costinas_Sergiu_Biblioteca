using System.ComponentModel.DataAnnotations;

namespace Biblioteca.Api;

public static class DataAnnotationsValidation
{
    public static Dictionary<string, string[]> Validate(object model)
    {
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        Validator.TryValidateObject(
            model,
            validationContext,
            validationResults,
            validateAllProperties: true);

        var errors = new Dictionary<string, List<string>>();
        foreach (var result in validationResults)
        {
            foreach (var memberName in result.MemberNames.DefaultIfEmpty(string.Empty))
            {
                if (!errors.TryGetValue(memberName, out var messages))
                {
                    messages = [];
                    errors[memberName] = messages;
                }

                messages.Add(result.ErrorMessage ?? "Valoarea nu este validă.");
            }
        }

        return errors.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray());
    }
}
