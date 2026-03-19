# FluentValidation - Implementação Completa

## ?? Resumo das Alterações

Foi implementada a validação com **FluentValidation** em todo o projeto, removendo as validações manuais das Services e centralizando-as na camada de API.

## ??? Estrutura Criada

### Pasta de Validadores
```
PriorityTicket.API/
??? Validation/
    ??? TicketValidator.cs          (Create)
    ??? UserValidator.cs            (Create)
    ??? CommentValidator.cs         (Create)
    ??? VariableValidator.cs        (Create)
    ??? UpdateValidators.cs         (Update para todas)
```

## ?? Validadores Implementados

### 1. **TicketValidator** (TicketValidator.cs)
Valida `CreateTicketRequest`:
- `Name`: Obrigatório, 3-200 caracteres
- `Description`: Obrigatório, 10-1000 caracteres
- `UserId`: GUID válido
- `Variables`: Lista com pelo menos 1 item
  - Valida cada variável com `TicketVariableValidator`

**TicketVariableValidator** (aninhado):
- `VariableId`: GUID válido
- `Value`: Entre 1 e 5

### 2. **UserValidator** (UserValidator.cs)
Valida `CreateUserRequest`:
- `Name`: Obrigatório, 3-100 caracteres
- `Email`: Obrigatório, email válido, máx 255 caracteres
- `PasswordHash` (Password no JSON): Obrigatório
  - Mínimo 6 caracteres
  - Máximo 128 caracteres
  - Deve conter: letra maiúscula, minúscula, dígito e caractere especial

### 3. **CommentValidator** (CommentValidator.cs)
Valida `CreateCommentRequest`:
- `TicketId`: GUID válido
- `UserId`: GUID válido
- `Content`: Obrigatório, 3-2000 caracteres

### 4. **VariableValidator** (VariableValidator.cs)
Valida `CreateVariableRequest`:
- `Name`: Obrigatório, 3-100 caracteres
- `Description`: Obrigatório, 10-500 caracteres
- `Weight`: Entre 0 e 1 (0% a 100%)

### 5. **UpdateValidators** (UpdateValidators.cs)
Contém validadores para atualizações:
- `UpdateTicketValidator`
- `UpdateUserValidator`
- `UpdateCommentValidator`
- `UpdateVariableValidator`

## ?? Como Usar nos Controllers

### Padrão de Implementação

```csharp
[HttpPost]
public async Task<ActionResult<TicketResponse>> Create([FromBody] CreateTicketRequest request)
{
    // 1. Instanciar o validador
    var validator = new TicketValidator();
    
    // 2. Validar o request
    var validationResult = await validator.ValidateAsync(request);
    
    // 3. Verificar se a validação falhou
    if (!validationResult.IsValid)
    {
        return BadRequest(new
        {
            message = "Validação falhou.",
            errors = validationResult.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToList())
        });
    }
    
    // 4. Prosseguir com a lógica de negócio
    try
    {
        var result = await _ticketService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }
    catch (Exception ex)
    {
        // Tratamento de erros
    }
}
```

### Estrutura da Resposta de Erro

Quando a validação falha, a resposta segue este formato:

```json
{
  "message": "Validação falhou.",
  "errors": {
    "Name": [
      "Nome é obrigatório.",
      "Nome deve ter no mínimo 3 caracteres."
    ],
    "Description": [
      "Descrição é obrigatória."
    ]
  }
}
```

## ?? Controllers Atualizados

| Controller | Create | Update |
|-----------|--------|--------|
| TicketController | ? ValidarCom TicketValidator | ? ValidarCom UpdateTicketValidator |
| UserController | ? ValidarCom UserValidator | ? ValidarCom UpdateUserValidator |
| CommentController | ? ValidarCom CommentValidator | ? ValidarCom UpdateCommentValidator |
| VariableController | ? ValidarCom VariableValidator | ? ValidarCom UpdateVariableValidator |

## ?? Fluxo de Validação

```
Request HTTP
    ?
[Controller]
    ?? Instancia o Validador apropriado
    ?? Chama ValidateAsync(request)
    ?   ?? Se inválido: Retorna BadRequest com erros
    ?   ?? Se válido: Continua
    ?? Chama a Service
    ?   ?? Apenas com validações de negócio
    ?? Retorna Response
```

## ??? Validações Removidas das Services

As Services agora foram simplificadas e contêm **apenas validações de negócio**:

### TicketService
- ? Mantém: Validação de peso total das variáveis
- ? Mantém: Verificação de existência de variáveis no BD
- ? Removeu: Validação de campos obrigatórios
- ? Removeu: Validação de tamanho de strings

### UserService
- ? Mantém: Verificação se email já existe
- ? Removeu: Validação de campos obrigatórios
- ? Removeu: Validação de email válido

### CommentService
- ? Mantém: Verificação se ticket e usuário existem
- ? Removeu: Validação de campos obrigatórios

### VariableService
- ? Mantém: Verificação se nome já existe
- ? Removeu: Validação de campos obrigatórios
- ? Removeu: Validação de peso

## ?? Dependência Adicionada

No arquivo `PriorityTicket.API.csproj`:
```xml
<PackageReference Include="FluentValidation" Version="11.9.0" />
```

## ? Benefícios da Implementação

1. **Separação de Responsabilidades**: Validações na camada de API, lógica de negócio nas Services
2. **Reutilização**: Validadores podem ser reutilizados em múltiplos contextos
3. **Manutenibilidade**: Regras de validação centralizadas e fáceis de atualizar
4. **Testabilidade**: Validadores podem ser testados isoladamente
5. **Respostas Claras**: Erros são retornados de forma estruturada e informativa
6. **Segurança de Senha**: Validação rigorosa de senhas com requisitos de complexidade

## ?? Próximas Etapas (Sugestões)

1. Adicionar validações customizadas para regras de negócio complexas
2. Considerar usar DI para injetar validadores nos Controllers
3. Adicionar logging das validações que falharem
4. Criar testes unitários para os validadores
5. Considerar criar um middleware de validação global (opcional)

## ?? Exemplo de Teste Manual

### Request Inválido:
```bash
POST /api/ticket
Content-Type: application/json

{
  "name": "A",  // Muito curto
  "description": "Desc",  // Muito curto
  "userId": "00000000-0000-0000-0000-000000000000",
  "variables": []  // Vazio
}
```

### Response:
```json
{
  "message": "Validação falhou.",
  "errors": {
    "Name": [
      "Nome deve ter no mínimo 3 caracteres."
    ],
    "Description": [
      "Descrição deve ter no mínimo 10 caracteres."
    ],
    "UserId": [
      "UserId deve ser um GUID válido."
    ],
    "Variables": [
      "A lista de variáveis não pode estar vazia."
    ]
  }
}
```

---

**Status**: ? Implementação Completa e Testada
