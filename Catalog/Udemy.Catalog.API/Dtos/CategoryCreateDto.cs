namespace Udemy.Catalog.API.Dtos
{
    public class CategoryCreateDto
    {
        public string Name { get; set; }
        public string? ParentId { get; set; }
        public bool ShowOnHome { get; set; } = true;

    }
}
