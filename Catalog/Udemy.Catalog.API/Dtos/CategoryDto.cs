using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Udemy.Catalog.API.Dtos
{
    public class CategoryDto
    {

        public string Id { get; set; }
        public string Name { get; set; }
        public string? ParentId { get; set; }
        public bool ShowOnHome { get; set; } = true;
    }
}
