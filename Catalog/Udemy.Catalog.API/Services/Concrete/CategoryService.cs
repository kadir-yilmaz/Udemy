using AutoMapper;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Udemy.Catalog.API.Dtos;
using Udemy.Catalog.API.Models;
using Udemy.Catalog.API.Options;
using Udemy.Catalog.API.Services.Abstract;

namespace Udemy.Catalog.API.Services.Concrete
{
    public class CategoryService : ICategoryService
    {
        private readonly IMongoCollection<Category> _categoryCollection;
        private readonly IMongoCollection<Course> _courseCollection;
        private readonly IMapper _mapper;

        public CategoryService(IMapper mapper, IOptions<DatabaseOptions> databaseSettings)
        {
            var settings = databaseSettings.Value;
            var client = new MongoClient(settings.ConnectionString);
            var database = client.GetDatabase(settings.DatabaseName);

            _categoryCollection = database.GetCollection<Category>(settings.CategoryCollectionName);
            _courseCollection = database.GetCollection<Course>(settings.CourseCollectionName);
            _mapper = mapper;
        }

        public async Task<List<CategoryDto>> GetAllAsync()
        {
            var categories = await _categoryCollection.Find(category => true).ToListAsync();
            return _mapper.Map<List<CategoryDto>>(categories);
        }

        public async Task<CategoryDto> GetByIdAsync(string id)
        {
            var category = await _categoryCollection.Find(x => x.Id == id).FirstOrDefaultAsync();

            if (category == null)
                return null;

            return _mapper.Map<CategoryDto>(category);
        }

        public async Task<CategoryDto> CreateAsync(CategoryCreateDto categoryDto)
        {
            var category = _mapper.Map<Category>(categoryDto);

            await _categoryCollection.InsertOneAsync(category);

            return _mapper.Map<CategoryDto>(category);
        }

        public async Task<bool> UpdateShowOnHomeAsync(string id, bool showOnHome)
        {
            var update = Builders<Category>.Update.Set(x => x.ShowOnHome, showOnHome);
            var result = await _categoryCollection.UpdateOneAsync(x => x.Id == id, update);
            return result.MatchedCount > 0;
        }

        public async Task<bool> UpdateAsync(CategoryUpdateDto dto)
        {
            var safeParentId = string.IsNullOrWhiteSpace(dto.ParentId) || dto.ParentId == dto.Id
                ? null
                : dto.ParentId;

            var update = Builders<Category>.Update
                .Set(x => x.Name, dto.Name)
                .Set(x => x.ParentId, safeParentId)
                .Set(x => x.ShowOnHome, dto.ShowOnHome);

            var result = await _categoryCollection.UpdateOneAsync(x => x.Id == dto.Id, update);
            return result.MatchedCount > 0;
        }

        public async Task<bool> DeleteAsync(string id, bool deleteCourses)
        {
            // Alt kategorilerin parent bagini temizle
            var childUpdate = Builders<Category>.Update.Set(x => x.ParentId, (string?)null);
            await _categoryCollection.UpdateManyAsync(x => x.ParentId == id, childUpdate);

            if (deleteCourses)
            {
                await _courseCollection.DeleteManyAsync(x => x.CategoryId == id);
            }

            var result = await _categoryCollection.DeleteOneAsync(x => x.Id == id);
            return result.DeletedCount > 0;
        }
    }
}
