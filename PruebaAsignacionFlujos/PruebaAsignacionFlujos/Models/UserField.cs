using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;

namespace PruebaAsignacionFlujos.Models
{
    public class UserField
    {
        [BsonId]
        public ObjectId Id { get; set; }

        [BsonElement("fieldCode")]
        public string FieldCode { get; set; }   // Ej: F-0001

        [BsonElement("fieldName")]
        public string FieldName { get; set; }   // Ej: Nombre

        [BsonElement("fieldType")]
        public string FieldType { get; set; }   // Ej: string, int, email

        [BsonElement("isRequired")]
        public bool IsRequired { get; set; }
    }
}
