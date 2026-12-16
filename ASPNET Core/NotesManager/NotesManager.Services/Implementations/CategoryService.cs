using FluentValidation;
using Microsoft.Extensions.Logging;
using NotesManager.Abstractions.Services;
using NotesManager.Data.Interfaces;
using NotesManager.Data.Models;
using NotesManager.Data.Repositories;
using NotesManager.Domain.DTO.Category;
using NotesManager.Domain.Models.Category;
using NotesManager.Domain.Response;
using NotesManager.Services.Mappings;

namespace NotesManager.Services.Implementations
{
    public class CategoryService : ICategoryService
    {
        private CategoryRepository _categoryRepository;
        private ILogger<CategoryService> _logger;
        private IValidator<CreateCategory> validator;
        private readonly IUnitOfWork UnitOfWork;

        public CategoryService(
            CategoryRepository categoryRepository,
            ILogger<CategoryService> logger,
            IValidator<CreateCategory> validator,
            IUnitOfWork unitOfWork
        )
        {
            this._categoryRepository = categoryRepository;
            this._logger = logger;
            this.validator = validator;
            this.UnitOfWork = unitOfWork;
        }

        /// <inheritdoc/>
        public Task<bool> CategoryExists(string name, int? IdToIgnore = null, CancellationToken cancellationToken = default)
        {
            return _categoryRepository.CategoryExists(name, IdToIgnore, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<CategoryDTO> CreateAsync(CreateCategory category, CancellationToken cancellationToken = default)
        {
            // Now instead of calling these categoryexits use the async validator by fluentvalidation
            await validator.ValidateAndThrowAsync(category, cancellationToken);

            Category categorycreated = await _categoryRepository.AddAsync(category.Name, category.Color, cancellationToken);

            // using unit of work pattern for saving the data in one save
            await UnitOfWork.SaveChangesAsync(cancellationToken);

            return categorycreated.ToDto();

        }

        /// <inheritdoc/>
        public async Task<List<CategoryDTO>> GetCategoriesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                List<Category> categories = await _categoryRepository.GetAll(cancellationToken);

                return categories.Select(c => c.ToDto()).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occured when getting the categories");
                throw;
            }
        }

        /// <inheritdoc/>
        public async Task<List<CategoryNotesDTO>> GetCategoriesNotesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _categoryRepository.GetCategoriesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occured when gettign the categories with notes");
                throw;
            }
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> DeleteCategoryAsync(int categoryid, CancellationToken cancellationToken = default)
        {
            // first check if there are any notes with that category
            bool notes_exists = await _categoryRepository.NotesExistsForCategory(categoryid, cancellationToken);
            if (notes_exists)
            {
                _logger.LogInformation("Notes Exists for Category Id ={categoryId}, These category can't be deleted", categoryid);
                return ServiceResult<bool>.Fail("Notes exists for these category, can't delete");
            }

            _logger.LogInformation("Deleting the Category with Id={Id}", categoryid);

            int updated_rows = await _categoryRepository.DeleteAsync(categoryid, cancellationToken);
            _logger.LogInformation("Affected Rows Count {Count}, while deleting the category with id={Id}", updated_rows, categoryid);
            if (updated_rows == 1)
            {
                return ServiceResult<bool>.Ok(true, "Category deleted successfully");
            }
            return ServiceResult<bool>.Error("Failed to delete category");
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> UpdateCategoryAsync(UpdateCategory category, CancellationToken cancellationToken = default)
        {
            // Check if the Category Exists
            _logger.LogInformation("Fetching the Details regarding the Category Id={Id}", category.Id);
            Category? categoryFetched = await _categoryRepository.GetAsync(category.Id, cancellationToken);
            if (categoryFetched == null)
            {
                _logger.LogInformation("No Category found with these Id={Id}. Hence unable to update", category.Id);
                return ServiceResult<bool>.Fail("No Category found with these id");
            }

            // Check if the provided name already exists on the Category
            bool nameAlreadyExists = await _categoryRepository.CategoryExists(category.Name, category.Id, cancellationToken);
            if (nameAlreadyExists)
            {
                _logger.LogInformation("Category for id={Id} Updating, provided Name={name} already exists", category.Id, category.Name);
                return ServiceResult<bool>.Fail("Category with these name already exists");
            }

            _logger.LogInformation("Updating the Category for Id={id}", category.Id);
            int updateRowcount = await _categoryRepository.UpdateAsync(category.Id, category.Name, category.Color, cancellationToken);
            if (updateRowcount == 1)
            {
                _logger.LogInformation("Updated the Category Name and Color for Id={Id}", category.Id);
                return ServiceResult<bool>.Ok(true, "Category updated Successfully");
            }

            _logger.LogWarning("While updating the Category the expected Row count should be 1 but recieved {Count} for CategoryId={Id}", updateRowcount, category.Id);
            return ServiceResult<bool>.Error("Error occured when updating the category");
        }
    }
}
