using FluentValidation;

namespace FCA_MauiApp.Validators;

// Exemplo de modelo para validacao
public class ExampleModel
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public int Age { get; set; }
}

// Exemplo de validador usando FluentValidation
public class ExampleValidator : AbstractValidator<ExampleModel>
{
    public ExampleValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome e obrigatorio")
            .MinimumLength(2).WithMessage("O nome deve ter pelo menos 2 caracteres")
            .MaximumLength(100).WithMessage("O nome deve ter no maximo 100 caracteres");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("O email e obrigatorio")
            .EmailAddress().WithMessage("Email invalido");

        RuleFor(x => x.Age)
            .InclusiveBetween(0, 150).WithMessage("Idade deve estar entre 0 e 150");
    }
}
