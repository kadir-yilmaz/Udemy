namespace Udemy.WebUI.Models.Catalogs
{
    public class CategoryViewModel
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string? ParentId { get; set; }
        public bool ShowOnHome { get; set; } = true;
    }
}
