using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Models;
using NotesManager.Domain.DTO.Category;

namespace NotesManager.Data.Repositories
{
    // Repository Pattern
    public class CategoryRepository
    {
        private NoteDbContext dbContext;

        // Injecting the DbContext in the Repository
        public CategoryRepository(NoteDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        /// <summary>
        /// Gets all categories that are not deleted.
        /// </summary>
        public Task<List<Category>> GetAll()
        {
            return dbContext.Category
                .AsNoTracking()
                .Where(c => c.DeletedAt == null)
                .ToListAsync();
        }

        /// <summary>
        /// Checks if a category name is already taken. Matches names that contain the given text.
        /// </summary>
        /// <param name="Name">Name to check.</param>
        /// <param name="IdToIgnore">Category id to skip, used when updating.</param>
        /// <returns>true if a matching category exists.</returns>
        public Task<bool> CategoryExists(string Name, int? IdToIgnore = null)
        {
            return dbContext.Category.Where(c => c.Name.Contains(Name) && c.DeletedAt == null && (!IdToIgnore.HasValue || c.Id != IdToIgnore.Value)).AnyAsync();
        }

        /// <summary>
        /// Gets all categories that are not deleted, with the number of notes in each.
        /// </summary>
        public Task<List<CategoryNotesDTO>> GetCategoriesAsync()
        {
            var categories = dbContext.Category
                             .AsNoTracking()
                             .Where(c => c.DeletedAt == null)
                             .Select(c => new CategoryNotesDTO()
                             {
                                 Id = c.Id,
                                 Color = c.Color,
                                 CreatedAt = c.CreatedAt,
                                 Name = c.Name,
                                 NotesCount = c.Notes.Count
                             });
            return categories.ToListAsync();
        }

        /// <summary>
        /// Adds a new category. It is saved when <see cref="Interfaces.IUnitOfWork.SaveChangesAsync"/> is called.
        /// </summary>
        /// <param name="Name">Name of the category.</param>
        /// <param name="Color">Color of the category.</param>
        /// <returns>The new category.</returns>
        public async Task<Category> AddAsync(string Name, string Color)
        {
            Category newCategory = new()
            {
                Color = Color,
                Name = Name,
                CreatedAt = DateTimeOffset.UtcNow
            };

            await dbContext.Category.AddAsync(newCategory);
            return newCategory;
        }

        /// <summary>
        /// Soft deletes a category by setting its DeletedAt date. Saves straight away.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <returns>Number of rows updated.</returns>
        public Task<int> DeleteAsync(int categoryId)
        {
            return dbContext.Category
                  .Where(c => c.Id == categoryId)
                  .ExecuteUpdateAsync(setters =>
                  {
                      setters.SetProperty(p => p.DeletedAt, DateTimeOffset.UtcNow);
                  });
        }

        /// <summary>
        /// Checks if any note uses the category.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <returns>true if at least one note uses it.</returns>
        public Task<bool> NotesExistsForCategory(int categoryId)
        {
            return dbContext.Notes
                .AnyAsync(n => n.CategoryId == categoryId);
        }

        /// <summary>
        /// Updates the name and color of a category. Saves straight away.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <param name="Name">New name.</param>
        /// <param name="Color">New color.</param>
        /// <returns>Number of rows updated.</returns>
        public Task<int> UpdateAsync(int categoryId, string Name, string Color)
        {
            return dbContext.Category
                .Where(c => c.Id == categoryId)
                .ExecuteUpdateAsync(setters =>
                {
                    setters.SetProperty(p => p.Name, Name);
                    setters.SetProperty(p => p.Color, Color);
                    setters.SetProperty(p => p.UpdatedAt, DateTimeOffset.UtcNow);
                });
        }

        /// <summary>
        /// Gets a category by id.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <returns>The category, or null if not found.</returns>
        public Task<Category?> GetAsync(int categoryId)
        {
            return dbContext.Category.AsNoTracking().FirstOrDefaultAsync(c => c.Id == categoryId);
        }
    }
}
