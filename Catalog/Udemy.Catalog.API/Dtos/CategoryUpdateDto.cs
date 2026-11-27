namespace Udemy.Catalog.API.Dtos
{
    public class CategoryUpdateDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ParentId { get; set; }
        public bool ShowOnHome { get; set; } = true;
    }
}
