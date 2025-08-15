using Microsoft.AspNetCore.Mvc;
using PruebaAsignacionFlujos.Models;
using PruebaAsignacionFlujos.UserFieldRepository;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;


[ApiController]
[Route("api/[controller]")]
public class FlowsController : ControllerBase
{
    private readonly UserFieldRepository _userFieldRepository;
    private readonly FlowRepository _flowRepository;




    public FlowsController(FlowRepository flowRepository, UserFieldRepository userFieldRepository)
    {
        _flowRepository = flowRepository;
        _userFieldRepository = userFieldRepository;
    }

    [HttpPost]
    public async Task<IActionResult> CreateFlow([FromBody] List<Flow> flows)
    {
        var finalMessages = new List<string>();
        int totalErrors = 0;
        var jsonResult = "";

        foreach (var flow in flows)
        {
            var (isValid, message) = await ValidateFlowAsync(flow, _userFieldRepository);

            if (!isValid)
            {
                finalMessages.Add($"Flujo '{flow.Id} - {flow.Name}' inválido: {message}");
                totalErrors++;
                continue;
            }

            var result = await _flowRepository.STP0001CreateFlowAsync(flow);

            if (!result.Success)
            {
                finalMessages.Add($"Flujo '{flow.Id} - {flow.Name}' - Novedad en paso 1: {result.Message}");
                totalErrors++;
            }
            //validar correo
            var validateEmailTask = ValidateEmailAsync(flow);
            //validar documento
            var validateDocumentTask = ValidateDocumentAsync(flow);
            //nombre completo
            var enrichNameTask = EnrichFullNameAsync(flow);
            //consumo simultaneo
            await Task.WhenAll(validateEmailTask, validateDocumentTask, enrichNameTask);

            // Acceder al resultado de cada tarea
            var emailResult = await validateEmailTask;
            var documentResult = await validateDocumentTask;
            var nameResult = await enrichNameTask;

            if (!emailResult.IsValid)
            {
                finalMessages.Add($"Flujo '{flow.Id} - {flow.Name}' - Novedad en paso 2: {emailResult.Message}");
                totalErrors++;
            }

            if (!documentResult.IsValid)
            {
                finalMessages.Add($"Flujo '{flow.Id} - {flow.Name}' - Novedad en paso 3: {documentResult.Message}");
                totalErrors++;
            }

            if (!nameResult.IsValid)
            {
                finalMessages.Add($"Flujo '{flow.Id} - {flow.Name}' - Novedad en paso 4: Error en construcción del nombre completo");
                totalErrors++;
            }

            // Envio de correo             
            var emailField = flow.Steps.FirstOrDefault(s => s.Code == "STP-0001")?.InputFields.FirstOrDefault(f => f.Code == "F-0007");
            var getAllFlows = await _flowRepository.GetFlowByIdAsync(flow.Id); // Espera el resultado real
            jsonResult = JsonSerializer.Serialize(getAllFlows);     // Serializa solo el contenido útil
            var emailService = new EmailService();
            await emailService.SendEmailAsync(emailField.Value, "Resultado del flujo", jsonResult);
        }

        if (totalErrors > 0)
        {
            return BadRequest(new { error = finalMessages });
        }
        else
            return Ok(new
            {
                message = "Todos los flujos fueron creados correctamente.",
                result = jsonResult
            });
    }


    [HttpGet("{id}")]
    public async Task<IActionResult> GetFlow(string id)
    {
        var flow = await _flowRepository.GetFlowByIdAsync(id);
        return flow == null ? NotFound() : Ok(flow);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllFlows()
    {
        var flows = await _flowRepository.GetAllFlowsAsync();
        return Ok(flows);
    }



    private async Task<(bool IsValid, string Message)> ValidateFlowAsync(Flow flow, UserFieldRepository fieldRepo)
    {
        //consulta todos los valores que pertenecen a la tabla de campos.
        var allFields = await fieldRepo.GetAllAsync();
        var requiredCodes = allFields.Where(f => f.IsRequired).Select(f => f.FieldCode).ToHashSet();
        var Codes = allFields.Select(f => f.FieldCode).ToHashSet();

        var allInputFields = flow.Steps.SelectMany(s => s.InputFields);
        var missingRequired = requiredCodes.Where(code => !allInputFields.Any(f => f.Code == code)).ToList();

        var missingField = flow.Steps.SelectMany(s => s.InputFields).Where(field => !Codes.Contains(field.Code)).Select(s => s.Code).ToList();

        //Verificar que todos los obligatorios están incluidos
        if (missingRequired.Any())
            return (false, $"Faltan campos obligatorios: {string.Join(", ", missingRequired)}");

        if (missingField.Any())
            return (false, $"Este campo no existe en la tabla: {string.Join(", ", missingField)}");
        return (true, "Flujo válido.");
    }

    private async Task<PruebaAsignacionFlujos.Models.ValidationResult> ValidateEmailAsync(Flow flow)
    {
        Flow secondFlowStep = JsonSerializer.Deserialize<Flow>(JsonSerializer.Serialize(flow));
        secondFlowStep.Steps = flow.Steps.Where(w => w.Code == "STP-0001").ToList();
        var emailField = secondFlowStep.Steps.SelectMany(s => s.InputFields).FirstOrDefault(f => f.Code == "F-0007");

        if (emailField == null || string.IsNullOrWhiteSpace(emailField.Value))
        {
            return new PruebaAsignacionFlujos.Models.ValidationResult
            {
                IsValid = false,
                Message = "El campo de correo electrónico está vacío o no existe"
            };
        }
        try
        {
            var addr = new System.Net.Mail.MailAddress(emailField.Value);

            Flow allCollectionById = await _flowRepository.GetFlowByIdAsync(flow.Id);

            var newStep = new Step
            {
                Code = "STP-0002",
                Name = "Validación de correo",
                InputFields = new List<Field>
            {
                new Field { Code = emailField.Code, Name = emailField.Name, Value = emailField.Value }
            },
                OutputFields = new List<string> { addr.Address == emailField.Value ? "Correo válido" : "Correo inválido" }
            };

            if (allCollectionById.Steps.Any(step => step.Code == "STP-0002"))
            {
                await _flowRepository.UpdateStepInFlowAsync(flow.Id, newStep);
            }
            else
            {
                await _flowRepository.AddStepToFlowAsync(flow.Id, newStep);
            }

            bool isValid = addr.Address == emailField.Value;

            return new PruebaAsignacionFlujos.Models.ValidationResult
            {
                IsValid = isValid,
                Message = isValid ? "Correo electrónico válido" : "Correo electrónico inválido"
            };
        }
        catch (Exception ex)
        {
            return new PruebaAsignacionFlujos.Models.ValidationResult
            {
                IsValid = false,
                Message = $"Error al validar el correo electrónico: {ex.Message}"
            };
        }
    }



    private async Task<PruebaAsignacionFlujos.Models.ValidationResult> ValidateDocumentAsync(Flow flow)
    {
        Flow secondFlowStep = JsonSerializer.Deserialize<Flow>(JsonSerializer.Serialize(flow));
        secondFlowStep.Steps = flow.Steps.Where(w => w.Code == "STP-0001").ToList();

        var tipoDocField = secondFlowStep.Steps.SelectMany(s => s.InputFields).FirstOrDefault(f => f.Code == "F-0005");
        var numeroDocField = secondFlowStep.Steps.SelectMany(s => s.InputFields).FirstOrDefault(f => f.Code == "F-0006");

        string tipoDoc = tipoDocField?.Value;
        string numeroDoc = numeroDocField?.Value;

        if (string.IsNullOrWhiteSpace(tipoDoc) || string.IsNullOrWhiteSpace(numeroDoc))
            return new PruebaAsignacionFlujos.Models.ValidationResult { IsValid = false, Message = "Tipo o número de documento vacío" };

        bool isValid = numeroDoc.Length >= 6;

        if (!isValid)
            return new PruebaAsignacionFlujos.Models.ValidationResult { IsValid = false, Message = "Número de documento demasiado corto" };

        Flow allCollectionById = await _flowRepository.GetFlowByIdAsync(flow.Id);

        var newStep = new Step
        {
            Code = "STP-0003",
            Name = "Validación de documento",
            InputFields = new List<Field>
        {
            new Field { Code = tipoDocField.Code, Name = tipoDocField.Name, Value = tipoDocField.Value },
            new Field { Code = numeroDocField.Code, Name = numeroDocField.Name, Value = numeroDocField.Value }
        },
            OutputFields = new List<string> { "Documento correcto" }
        };

        if (allCollectionById.Steps.Any(step => step.Code == "STP-0003"))
        {
            await _flowRepository.UpdateStepInFlowAsync(flow.Id, newStep);
        }
        else
        {
            await _flowRepository.AddStepToFlowAsync(flow.Id, newStep);
        }

        return new PruebaAsignacionFlujos.Models.ValidationResult { IsValid = true, Message = "Documento validado correctamente" };
    }

    private async Task<PruebaAsignacionFlujos.Models.ValidationResult> EnrichFullNameAsync(Flow flow)
    {
        // Clonar el flujo y filtrar solo el paso STP-0001
        Flow secondFlowStep = System.Text.Json.JsonSerializer.Deserialize<Flow>(JsonSerializer.Serialize(flow));
        secondFlowStep.Steps = flow.Steps.Where(w => w.Code == "STP-0001").ToList();

        // Obtener los campos necesarios
        var primerNombre = secondFlowStep.Steps.SelectMany(s => s.InputFields).FirstOrDefault(f => f.Code == "F-0001")?.Value ?? "";
        var segundoNombre = secondFlowStep.Steps.SelectMany(s => s.InputFields).FirstOrDefault(f => f.Code == "F-0002")?.Value ?? "";
        var primerApellido = secondFlowStep.Steps.SelectMany(s => s.InputFields).FirstOrDefault(f => f.Code == "F-0003")?.Value ?? "";
        var segundoApellido = secondFlowStep.Steps.SelectMany(s => s.InputFields).FirstOrDefault(f => f.Code == "F-0004")?.Value ?? "";

        // Validar que al menos un campo tenga valor
        if (string.IsNullOrWhiteSpace(primerNombre) &&
            string.IsNullOrWhiteSpace(segundoNombre) &&
            string.IsNullOrWhiteSpace(primerApellido) &&
            string.IsNullOrWhiteSpace(segundoApellido))
        {
            return new PruebaAsignacionFlujos.Models.ValidationResult
            {
                IsValid = false,
                Message = "No se encontró información para construir el nombre completo"
            };
        }
        // Construir nombre completo
        var nombreCompleto = $"{primerNombre} {segundoNombre} {primerApellido} {segundoApellido}".Trim();

        // Crear el nuevo paso STP-0004
        var newStep = new Step
        {
            Code = "STP-0004",
            Name = "Nombre completo",
            InputFields = new List<Field>
        {
            new Field { Code = "F-0001", Name = "Primer nombre", Value = primerNombre },
            new Field { Code = "F-0002", Name = "Segundo nombre", Value = segundoNombre },
            new Field { Code = "F-0003", Name = "Primer apellido", Value = primerApellido },
            new Field { Code = "F-0004", Name = "Segundo apellido", Value = segundoApellido }
        },
            OutputFields = new List<string> { nombreCompleto }
        };

        // Verificar si el paso ya existe
        Flow allCollectionById = await _flowRepository.GetFlowByIdAsync(flow.Id);

        if (allCollectionById.Steps.Any(step => step.Code == "STP-0004"))
        {
            await _flowRepository.UpdateStepInFlowAsync(flow.Id, newStep);
        }
        else
        {
            await _flowRepository.AddStepToFlowAsync(flow.Id, newStep);
        }

        return new PruebaAsignacionFlujos.Models.ValidationResult
        {
            IsValid = true,
            Message = $"Nombre completo generado: {nombreCompleto}"
        };
    }
}
