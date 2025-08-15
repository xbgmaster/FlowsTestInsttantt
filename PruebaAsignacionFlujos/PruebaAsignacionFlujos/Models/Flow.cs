using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace PruebaAsignacionFlujos.Models
{
    public class Flow
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public string Id { get; set; }

        public string Name { get; set; }
        public List<Step> Steps { get; set; }

    }
}
