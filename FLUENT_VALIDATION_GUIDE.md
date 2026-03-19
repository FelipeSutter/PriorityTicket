# FluentValidation - Guia de Extensão e Customização

## ?? Como Adicionar Novas Validações

### Exemplo 1: Adicionar Validação Customizada ao TicketValidator

```csharp
// Em TicketValidator.cs
public class TicketValidator : AbstractValidator<CreateTicketRequest>
{
    public TicketValidator()
    {
        ValidateName();
        ValidateDescription();
        ValidateUserId();
        ValidateVariables();
        ValidateTicketPriority();  // ? Novo
    }

    // ... métodos existentes ...

    /// <summary>
    /// Valida se a prioridade inicial do ticket é válida
    /// </summary>
    private void ValidateTicketPriority()
    {
        RuleFor(x => x.Priority)
            .IsInEnum()
            .WithMessage("Prioridade deve ser um valor válido.");
    }
}
```

### Exemplo 2: Adicionar Validador de Dependência (Async)

```csharp
// Validação assíncrona que consulta o banco
public class TicketValidator : AbstractValidator<CreateTicketRequest>
{
    private readonly IUserRepository _userRepository;

    public TicketValidator(IUserRepository userRepository)
    {
        _userRepository = userRepository;
        
        ValidateName();
        ValidateDescription();
        ValidateUserId();
        ValidateVariables();
        ValidateUserExists();  // ? Validação assíncrona
    }

    /// <summary>
    /// Valida se o usuário existe no banco de dados
    /// </summary>
    private void ValidateUserExists()
    {
        RuleFor(x => x.UserId)
            .MustAsync(async (userId, cancellation) =>
            {
                var user = await _userRepository.GetByIdAsync(userId);
                return user != null;
            })
            .WithMessage("Usuário com o ID especificado não existe.");
    }
}
```

### Exemplo 3: Validação com Lógica Complexa

```csharp
// Validar que o somatório de pesos não ultrapassa 100%
public class TicketValidator : AbstractValidator<CreateTicketRequest>
{
    private readonly IVariableRepository _variableRepository;

    public TicketValidator(IVariableRepository variableRepository)
    {
        _variableRepository = variableRepository;
        
        ValidateName();
        ValidateDescription();
        ValidateUserId();
        ValidateVariables();
        ValidateTotalWeight();  // ? Lógica complexa
    }

    /// <summary>
    /// Valida se a soma dos pesos das variáveis não ultrapassa 100%
    /// </summary>
    private void ValidateTotalWeight()
    {
        RuleFor(x => x.Variables)
            .MustAsync(async (variables, cancellation) =>
            {
                var variableIds = variables.Select(v => v.VariableId);
                var dbVariables = await _variableRepository.GetByIdListAsync(variableIds);
                
                var totalWeight = variables
                    .Join(dbVariables, 
                        v => v.VariableId, 
                        dv => dv.Id,
                        (v, dv) => dv.Weight)
                    .Sum();

                return totalWeight <= 1;
            })
            .WithMessage("A soma dos pesos das variáveis não pode ultrapassar 100%.");
    }
}
```

## ?? Como Integrar Validadores com DI

### Opção 1: Injetar via Construtor (Recomendado)

```csharp
// Em IServiceCollection extension
public static void StartDependencyInjection(this IServiceCollection services)
{
    // ... serviços existentes ...
    
    // Registrar validadores
    services.AddScoped<TicketValidator>();
    services.AddScoped<UserValidator>();
    services.AddScoped<CommentValidator>();
    services.AddScoped<VariableValidator>();
    services.AddScoped<UpdateTicketValidator>();
    services.AddScoped<UpdateUserValidator>();
    services.AddScoped<UpdateCommentValidator>();
    services.AddScoped<UpdateVariableValidator>();
}

// No Controller
[ApiController]
[Route("api/[controller]")]
public class TicketController : ControllerBase
{
    private readonly ITicketService _ticketService;
    private readonly TicketValidator _ticketValidator;  // ? Injetado

    public TicketController(ITicketService ticketService, TicketValidator ticketValidator)
    {
        _ticketService = ticketService;
        _ticketValidator = ticketValidator;
    }

    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Create([FromBody] CreateTicketRequest request)
    {
        var validationResult = await _ticketValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                message = "Validação falhou.",
                errors = validationResult.Errors.GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToList())
            });
        }
        // ... resto do código ...
    }
}
```

## ?? Customizar Mensagens de Erro

### Mensagens Localizadas

```csharp
public class TicketValidator : AbstractValidator<CreateTicketRequest>
{
    public TicketValidator()
    {
        ValidateName();
    }

    private void ValidateName()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("O campo 'Nome' é obrigatório.")  // Português
            .MinimumLength(3)
            .WithMessage("O campo 'Nome' deve conter no mínimo 3 caracteres.")
            .MaximumLength(200)
            .WithMessage("O campo 'Nome' não pode exceder 200 caracteres.");
    }
}
```

### Mensagens com Contexto

```csharp
RuleFor(x => x.Email)
    .NotEmpty()
    .WithMessage("Email é obrigatório.")
    .EmailAddress()
    .WithMessage(x => $"O email '{x.Email}' não é válido.");
```

## ?? Testes Unitários para Validadores

```csharp
using NUnit.Framework;
using FluentValidation.TestHelper;

[TestFixture]
public class TicketValidatorTests
{
    private TicketValidator _validator;

    [SetUp]
    public void Setup()
    {
        _validator = new TicketValidator();
    }

    [Test]
    public void ShouldHaveErrorWhenNameIsEmpty()
    {
        var model = new CreateTicketRequest 
        { 
            Name = "",
            Description = "Valid description",
            UserId = Guid.NewGuid(),
            Variables = new List<TicketVariableDto> 
            { 
                new() { VariableId = Guid.NewGuid(), Value = 3 } 
            }
        };

        _validator.TestValidate(model)
            .ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Nome é obrigatório.");
    }

    [Test]
    public void ShouldHaveErrorWhenNameIsTooShort()
    {
        var model = new CreateTicketRequest 
        { 
            Name = "AB",
            Description = "Valid description",
            UserId = Guid.NewGuid(),
            Variables = new List<TicketVariableDto> 
            { 
                new() { VariableId = Guid.NewGuid(), Value = 3 } 
            }
        };

        _validator.TestValidate(model)
            .ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Nome deve ter no mínimo 3 caracteres.");
    }

    [Test]
    public void ShouldNotHaveErrorWhenModelIsValid()
    {
        var model = new CreateTicketRequest 
        { 
            Name = "Valid Name",
            Description = "Valid description",
            UserId = Guid.NewGuid(),
            Variables = new List<TicketVariableDto> 
            { 
                new() { VariableId = Guid.NewGuid(), Value = 3 } 
            }
        };

        _validator.TestValidate(model)
            .ShouldNotHaveValidationErrorFor(x => x.Name);
    }
}
```

## ?? Validadores Reutilizáveis

Criar validadores que podem ser reutilizados em múltiplas classes:

```csharp
/// <summary>
/// Validador reutilizável para strings comuns
/// </summary>
public static class CommonValidators
{
    public static IRuleBuilderOptions<T, string> ValidateCommonName<T>(
        this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Nome é obrigatório.")
            .MinimumLength(3).WithMessage("Nome deve ter no mínimo 3 caracteres.")
            .MaximumLength(100).WithMessage("Nome não pode exceder 100 caracteres.");
    }

    public static IRuleBuilderOptions<T, string> ValidateCommonDescription<T>(
        this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Descrição é obrigatória.")
            .MinimumLength(10).WithMessage("Descrição deve ter no mínimo 10 caracteres.")
            .MaximumLength(1000).WithMessage("Descrição não pode exceder 1000 caracteres.");
    }
}

// Uso nos validadores
public class TicketValidator : AbstractValidator<CreateTicketRequest>
{
    public TicketValidator()
    {
        RuleFor(x => x.Name).ValidateCommonName();
        RuleFor(x => x.Description).ValidateCommonDescription();
    }
}
```

## ?? Validadores com Suporte a Múltiplos Idiomas

```csharp
public class TicketValidator : AbstractValidator<CreateTicketRequest>
{
    private readonly string _language;

    public TicketValidator(string language = "pt-BR")
    {
        _language = language;
        ValidateName();
    }

    private void ValidateName()
    {
        var emptyMessage = _language == "pt-BR" 
            ? "Nome é obrigatório." 
            : "Name is required.";
        
        var minLengthMessage = _language == "pt-BR"
            ? "Nome deve ter no mínimo 3 caracteres."
            : "Name must have at least 3 characters.";

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(emptyMessage)
            .MinimumLength(3).WithMessage(minLengthMessage);
    }
}
```

## ?? Checklist para Adicionar Novo Validador

- [ ] Criar classe em `PriorityTicket.API/Validation/`
- [ ] Herdar de `AbstractValidator<RequestType>`
- [ ] Criar métodos privados para cada campo
- [ ] Chamar todos os métodos no construtor
- [ ] Adicionar comentários XML (///)
- [ ] Usar mensagens de erro em português
- [ ] Testes unitários (opcional mas recomendado)
- [ ] Injetar no Controller apropriado
- [ ] Testar com requisições HTTP

## ?? Exemplo Completo: Novo Validador

```csharp
using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para requisições de Relatório
/// </summary>
public class ReportValidator : AbstractValidator<CreateReportRequest>
{
    public ReportValidator()
    {
        ValidateTitle();
        ValidateDescription();
        ValidateDateRange();
    }

    /// <summary>
    /// Valida o título do relatório
    /// </summary>
    private void ValidateTitle()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Título é obrigatório.")
            .MinimumLength(5)
            .WithMessage("Título deve ter no mínimo 5 caracteres.")
            .MaximumLength(150)
            .WithMessage("Título não pode exceder 150 caracteres.");
    }

    /// <summary>
    /// Valida a descrição do relatório
    /// </summary>
    private void ValidateDescription()
    {
        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("Descrição é obrigatória.")
            .MaximumLength(2000)
            .WithMessage("Descrição não pode exceder 2000 caracteres.");
    }

    /// <summary>
    /// Valida o intervalo de datas
    /// </summary>
    private void ValidateDateRange()
    {
        RuleFor(x => x.StartDate)
            .NotEmpty()
            .WithMessage("Data de início é obrigatória.");

        RuleFor(x => x.EndDate)
            .NotEmpty()
            .WithMessage("Data de fim é obrigatória.")
            .GreaterThan(x => x.StartDate)
            .WithMessage("Data de fim deve ser posterior à data de início.");
    }
}
```

---

**Referências**:
- [FluentValidation Docs](https://docs.fluentvalidation.net)
- [FluentValidation GitHub](https://github.com/FluentValidation/FluentValidation)
