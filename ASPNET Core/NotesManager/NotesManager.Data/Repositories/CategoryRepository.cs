using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Models;
using NotesManager.Domain.DTO.Category;

namespace NotesManager.Data.Repositories
{
    // Repository Pattern
    public class CategoryRepository
    {
        private readonly NoteDbContext dbContext;

        // Injecting the DbContext in the Repository
        public CategoryRepository(NoteDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        /// <summary>
        /// Gets all categories that are not deleted.
        /// </summary>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<List<Category>> GetAll(CancellationToken cancellationToken = default)
        {
            return dbContext.Category
                .AsNoTracking()
                .Where(c => c.DeletedAt == null)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Checks if a category name is already taken. The name must match exactly; case is ignored by the database collation.
        /// </summary>
        /// <param name="Name">Name to check.</param>
        /// <param name="IdToIgnore">Category id to skip, used when updating.</param>
        /// <returns>true if a matching category exists.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<bool> CategoryExists(string Name, int? IdToIgnore = null, CancellationToken cancellationToken = default)
        {
            // Equality, not Contains: "Work" must not clash with an existing "Homework"
            return dbContext.Category.Where(c => c.Name == Name && c.DeletedAt == null && (!IdToIgnore.HasValue || c.Id != IdToIgnore.Value)).AnyAsync(cancellationToken);
        }

        /// <summary>
        /// Checks if a category exists and is not deleted, so notes can use it.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        /// <returns>true if the category can be used.</returns>
        public Task<bool> IsActiveAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            return dbContext.Category.AnyAsync(c => c.Id == categoryId && c.DeletedAt == null, cancellationToken);
        }

        /// <summary>
        /// Gets all categories that are not deleted, with the number of notes in each.
        /// </summary>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<List<CategoryNotesDTO>> GetCategoriesAsync(CancellationToken cancellationToken = default)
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
            return categories.ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Adds a new category. It is saved when <see cref="Interfaces.IUnitOfWork.SaveChangesAsync"/> is called.
        /// </summary>
        /// <param name="Name">Name of the category.</param>
        /// <param name="Color">Color of the category.</param>
        /// <returns>The new category.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public async Task<Category> AddAsync(string Name, string Color, CancellationToken cancellationToken = default)
        {
            Category newCategory = new()
            {
                Color = Color,
                Name = Name,
                CreatedAt = DateTimeOffset.UtcNow
            };

            await dbContext.Category.AddAsync(newCategory, cancellationToken);
            return newCategory;
        }

        /// <summary>
        /// Soft deletes a category by setting its DeletedAt date. Saves straight away.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <returns>Number of rows updated.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<int> DeleteAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            return dbContext.Category
                  .Where(c => c.Id == categoryId)
                  .ExecuteUpdateAsync(setters =>
                  {
                      setters.SetProperty(p => p.DeletedAt, DateTimeOffset.UtcNow);
                  }, cancellationToken);
        }

        /// <summary>
        /// Checks if any note uses the category.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <returns>true if at least one note uses it.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<bool> NotesExistsForCategory(int categoryId, CancellationToken cancellationToken = default)
        {
            return dbContext.Notes
                .AnyAsync(n => n.CategoryId == categoryId, cancellationToken);
        }

        /// <summary>
        /// Updates the name and color of a category. Saves straight away.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <param name="Name">New name.</param>
        /// <param name="Color">New color.</param>
        /// <returns>Number of rows updated.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<int> UpdateAsync(int categoryId, string Name, string Color, CancellationToken cancellationToken = default)
        {
            return dbContext.Category
                .Where(c => c.Id == categoryId)
                .ExecuteUpdateAsync(setters =>
                {
                    setters.SetProperty(p => p.Name, Name);
                    setters.SetProperty(p => p.Color, Color);
                    setters.SetProperty(p => p.UpdatedAt, DateTimeOffset.UtcNow);
                }, cancellationToken);
        }

        /// <summary>
        /// Gets a category by id.
        /// </summary>
        /// <param name="categoryId">Id of the category.</param>
        /// <returns>The category, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<Category?> GetAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            return dbContext.Category.AsNoTracking().FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken);
        }
    }
}
