using Microsoft.AspNetCore.Mvc;
using PruebaAsignacionFlujos.Models;
using PruebaAsignacionFlujos.UserFieldRepository;

[ApiController]
[Route("api/[controller]")]
public class UserFieldsController : ControllerBase
{
    private readonly UserFieldRepository _repository;

    public UserFieldsController(UserFieldRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("consultarCampos")]
    public async Task<IActionResult> GetAllFields()
    {
        var fields = await _repository.GetAllAsync();
        return Ok(fields);
    }

    [HttpPost("poblarCamposPorDefecto")]
    public async Task<IActionResult> SeedFields()
    {
        var allFields = await _repository.GetAllAsync();


        if (await _repository.SeedUserFieldsDefaultAsync(_repository, allFields))
            return Ok("Campos insertados correctamente.");
        else
            return BadRequest("Campos ya existen");
    }

    [HttpPost("poblarCamposManual")]
    public async Task<IActionResult> SeedFields([FromBody] List<UserField> entityUser)
    {

        var allFields = await _repository.GetAllAsync();

        string strDuplicate = "";

        foreach (var item in allFields)
        {
            if (entityUser.Any(a => a.FieldCode == item.FieldCode))
                strDuplicate += item.FieldCode + " ";
        }

        if (strDuplicate == "")
        {
            await _repository.SeedUserFieldsAsync(_repository, entityUser);
            return Ok("Campos insertados correctamente.");

        }
        else
            return BadRequest($"Estos campos ya existen: {strDuplicate}");
    }

}


