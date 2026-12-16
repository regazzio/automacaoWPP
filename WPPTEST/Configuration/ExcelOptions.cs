using Microsoft.Extensions.Options;

namespace WPPTEST.Configuration;

public sealed class ExcelOptions
{
    public const string SectionName = "Excel";

    public string WorkbookPath { get; set; } = "";
    public string SheetName { get; set; } = "";

    // Coluna onde o intervalo começa e que também serve para achar a última linha preenchida.
    public string ReferenceColumn { get; set; } = "";
    public int StartRow { get; set; }
    public string EndColumn { get; set; } = "";

    // Coluna do total de produção, lida na última linha do intervalo.
    public string ValueColumn { get; set; } = "";
}

internal sealed class ExcelOptionsValidator : IValidateOptions<ExcelOptions>
{
    public ValidateOptionsResult Validate(string? name, ExcelOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.WorkbookPath)) errors.Add("Excel:WorkbookPath não configurado.");
        if (string.IsNullOrWhiteSpace(options.SheetName)) errors.Add("Excel:SheetName não configurado.");
        if (string.IsNullOrWhiteSpace(options.ReferenceColumn)) errors.Add("Excel:ReferenceColumn não configurado.");
        if (string.IsNullOrWhiteSpace(options.EndColumn)) errors.Add("Excel:EndColumn não configurado.");
        if (string.IsNullOrWhiteSpace(options.ValueColumn)) errors.Add("Excel:ValueColumn não configurado.");
        if (options.StartRow < 1) errors.Add("Excel:StartRow deve ser maior que zero.");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
