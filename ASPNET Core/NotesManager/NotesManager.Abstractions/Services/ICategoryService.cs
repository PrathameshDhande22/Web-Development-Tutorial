using NotesManager.Domain.DTO.Category;
using NotesManager.Domain.Models.Category;
using NotesManager.Domain.Response;

namespace NotesManager.Abstractions.Services
{
    public interface ICategoryService
    {
        /// <summary>
        /// Gets all categories.
        /// </summary>
        public Task<List<CategoryDTO>> GetCategoriesAsync();

        /// <summary>
        /// Gets all categories with the number of notes in each.
        /// </summary>
        public Task<List<CategoryNotesDTO>> GetCategoriesNotesAsync();
        /// <summary>
        /// Validates and creates a new category.
        /// </summary>
        /// <param name="category">Name and color of the category.</param>
        /// <returns>The new category.</returns>
        /// <exception cref="FluentValidation.ValidationException">When the data is not valid.</exception>
        public Task<CategoryDTO> CreateAsync(CreateCategory category);

        /// <summary>
        /// Checks if a category name is already taken.
        /// </summary>
        /// <param name="name">Name to check.</param>
        /// <param name="IdToIgnore">Category id to skip, used when updating.</param>
        /// <returns>true if the name is taken.</returns>
        public Task<bool> CategoryExists(string name, int? IdToIgnore);
        /// <summary>
        /// Deletes a category. It fails if any note still uses it.
        /// </summary>
        /// <param name="categoryid">Id of the category.</param>
        public Task<ServiceResult<bool>> DeleteCategoryAsync(int categoryid);
        /// <summary>
        /// Updates a category's name and color. It fails if the category is not found or the name is taken.
        /// </summary>
        /// <param name="category">Id, new name and color.</param>
        public Task<ServiceResult<bool>> UpdateCategoryAsync(UpdateCategory category);
    }
}
