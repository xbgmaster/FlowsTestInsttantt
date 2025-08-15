using MongoDB.Driver;
using PruebaAsignacionFlujos.Models;

public class FlowRepository
{
    private readonly IMongoCollection<Flow> _flowsCollection;

    public FlowRepository(IMongoClient mongoClient)
    {
        var database = mongoClient.GetDatabase("FlowTestDb");
        _flowsCollection = database.GetCollection<Flow>("Flows");
    }

    public async Task<List<Flow>> GetAllFlowsAsync()
    {
        return await _flowsCollection.Find(_ => true).ToListAsync();
    }

    public async Task<Flow?> GetFlowByIdAsync(string id)
    {
        return await _flowsCollection.Find(f => f.Id == id).FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string Message)> STP0001CreateFlowAsync(Flow flow)
    {
        Flow fistFlowStep = System.Text.Json.JsonSerializer.Deserialize<Flow>(System.Text.Json.JsonSerializer.Serialize(flow));


        fistFlowStep.Steps = flow.Steps.Where(w => w.Code == "STP-0001").ToList();

        var filter = Builders<Flow>.Filter.Eq(f => f.Id, fistFlowStep.Id);

        var existing = await _flowsCollection.Find(f => f.Id == fistFlowStep.Id).FirstOrDefaultAsync();
        if (existing != null)
        {
            foreach (var step in fistFlowStep.Steps)
            {
                if (step.OutputFields.Any())
                {
                    step.OutputFields[0] = "Se ha procesado la actualizacion del usuario";
                }
            }
            await _flowsCollection.ReplaceOneAsync(filter, fistFlowStep);
            return (true, $"Ya existe un flujo con el ID '{fistFlowStep.Id}' se actualizaron datos.");
        }
        foreach (var step in fistFlowStep.Steps)
        {
            if (step.OutputFields.Any())
            {
                step.OutputFields[0] = "Se ha procesado la creacion del usuario";
            }
        }
        await _flowsCollection.InsertOneAsync(fistFlowStep);
        return (true, "Flujo creado correctamente.");
    }




    public async Task UpdateFlowAsync(string id, Flow updatedFlow)
    {
        await _flowsCollection.ReplaceOneAsync(f => f.Id == id, updatedFlow);
    }

    public async Task DeleteFlowAsync(string id)
    {
        await _flowsCollection.DeleteOneAsync(f => f.Id == id);
    }

    public async Task AddStepToFlowAsync(string flowId, Step newStep)
    {
        var update = Builders<Flow>.Update.Push(f => f.Steps, newStep);
        await _flowsCollection.UpdateOneAsync(f => f.Id == flowId, update);
    }

    public async Task UpdateStepInFlowAsync(string flowId, Step updatedStep)
    {
        // Buscar el flujo
        var flow = await _flowsCollection.Find(f => f.Id == flowId).FirstOrDefaultAsync();
        if (flow == null)
            return;

        // Buscar el índice del paso con el mismo código
        var index = flow.Steps.FindIndex(s => s.Code == updatedStep.Code);
        if (index < 0)
            return; // No existe el paso, no se actualiza

        // Actualizar el paso en la posición encontrada
        var update = Builders<Flow>.Update.Set($"Steps.{index}", updatedStep);
        await _flowsCollection.UpdateOneAsync(f => f.Id == flowId, update);
    }



}
