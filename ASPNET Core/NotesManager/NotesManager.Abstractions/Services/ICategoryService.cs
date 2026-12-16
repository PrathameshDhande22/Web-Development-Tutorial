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
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<List<CategoryDTO>> GetCategoriesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all categories with the number of notes in each.
        /// </summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<List<CategoryNotesDTO>> GetCategoriesNotesAsync(CancellationToken cancellationToken = default);
        /// <summary>
        /// Validates and creates a new category.
        /// </summary>
        /// <param name="category">Name and color of the category.</param>
        /// <returns>The new category.</returns>
        /// <exception cref="FluentValidation.ValidationException">When the data is not valid.</exception>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<CategoryDTO> CreateAsync(CreateCategory category, CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks if a category name is already taken.
        /// </summary>
        /// <param name="name">Name to check.</param>
        /// <param name="IdToIgnore">Category id to skip, used when updating.</param>
        /// <returns>true if the name is taken.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<bool> CategoryExists(string name, int? IdToIgnore, CancellationToken cancellationToken = default);
        /// <summary>
        /// Deletes a category. It fails if any note still uses it.
        /// </summary>
        /// <param name="categoryid">Id of the category.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<ServiceResult<bool>> DeleteCategoryAsync(int categoryid, CancellationToken cancellationToken = default);
        /// <summary>
        /// Updates a category's name and color. It fails if the category is not found or the name is taken.
        /// </summary>
        /// <param name="category">Id, new name and color.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<ServiceResult<bool>> UpdateCategoryAsync(UpdateCategory category, CancellationToken cancellationToken = default);
    }
}
