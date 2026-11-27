using Microsoft.AspNetCore.Mvc;
using Udemy.Catalog.API.Dtos;
using Udemy.Catalog.API.Services.Abstract;

namespace Udemy.Catalog.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // GET api/categories
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var response = await _categoryService.GetAllAsync();

            if (response == null || !response.Any())
                return NotFound(new { Message = "No categories found." });

            return Ok(response);
        }

        // GET api/categories/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            var response = await _categoryService.GetByIdAsync(id);

            if (response == null)
                return NotFound(new { Message = "Category not found." });

            return Ok(response);
        }

        // POST api/categories
        [HttpPost]
        public async Task<IActionResult> Create(CategoryCreateDto categoryDto)
        {
            var createdCategory = await _categoryService.CreateAsync(categoryDto);

            if (createdCategory == null)
                return BadRequest(new { Message = "Category could not be created." });

            return CreatedAtAction(nameof(GetById), new { id = createdCategory.Id }, createdCategory);
        }

        // PUT api/categories/{id}/show-on-home
        [HttpPut("{id}/show-on-home")]
        public async Task<IActionResult> UpdateShowOnHome(string id, [FromBody] bool showOnHome)
        {
            var updated = await _categoryService.UpdateShowOnHomeAsync(id, showOnHome);
            if (!updated)
                return NotFound(new { Message = "Category not found." });

            return NoContent();
        }

        // PUT api/categories
        [HttpPut]
        public async Task<IActionResult> Update(CategoryUpdateDto dto)
        {
            var updated = await _categoryService.UpdateAsync(dto);
            if (!updated)
                return NotFound(new { Message = "Category not found." });

            return NoContent();
        }

        // DELETE api/categories/{id}?deleteCourses=false
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id, [FromQuery] bool deleteCourses = false)
        {
            var deleted = await _categoryService.DeleteAsync(id, deleteCourses);
            if (!deleted)
                return NotFound(new { Message = "Category not found." });

            return NoContent();
        }
    }
}
