using MongoDB.Driver;
using PruebaAsignacionFlujos.Models;

namespace PruebaAsignacionFlujos.UserFieldRepository
{
    public class UserFieldRepository
    {
        private readonly IMongoCollection<UserField> _collection;

        public UserFieldRepository(IMongoDatabase database)
        {
            _collection = database.GetCollection<UserField>("userFields");
        }

        public async Task<List<UserField>> GetAllAsync()
        {
            return await _collection.Find(_ => true).ToListAsync();
        }

        public async Task<bool> SeedUserFieldsDefaultAsync(UserFieldRepository repo, List<UserField> allFields)
        {
            var fields = new List<UserField>
            {
                new UserField { FieldCode = "F-0001", FieldName = "Primer nombre", FieldType = "string", IsRequired = true },
                new UserField { FieldCode = "F-0002", FieldName = "Segundo nombre", FieldType = "string", IsRequired = false },
                new UserField { FieldCode = "F-0003", FieldName = "Primer apellido", FieldType = "string", IsRequired = true },
                new UserField { FieldCode = "F-0004", FieldName = "Segundo apellido", FieldType = "string", IsRequired = false },
                new UserField { FieldCode = "F-0005", FieldName = "Tipo de documento", FieldType = "string", IsRequired = true },
                new UserField { FieldCode = "F-0006", FieldName = "Numero de documento", FieldType = "string", IsRequired = true },
                new UserField { FieldCode = "F-0007", FieldName = "Correo Electronico", FieldType = "string", IsRequired = true }
            };
            fields.RemoveAll(f => allFields.Any(af => af.FieldCode == f.FieldCode));
            if (fields.Count > 0)
            {
                await repo.AddManyAsync(fields);
                return true;
            }
            else
                return false;

        }

        public async Task SeedUserFieldsAsync(UserFieldRepository repo, List<UserField> entityUser)
        {
            await repo.AddManyAsync(entityUser);
        }




        public async Task<UserField> GetByCodeAsync(string code)
        {
            return await _collection.Find(f => f.FieldCode == code).FirstOrDefaultAsync();
        }

        public async Task AddAsync(UserField field)
        {
            await _collection.InsertOneAsync(field);
        }

        public async Task AddManyAsync(IEnumerable<UserField> fields)
        {
            await _collection.InsertManyAsync(fields);
        }

    }

}
