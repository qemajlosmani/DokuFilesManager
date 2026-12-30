using DokuFilesManager.Contracts.Categories;
using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Storage;

namespace DokuFilesManager.Application.Abstraction;

public interface ICategoriesService
{
    Task<List<CategoryNodeResponse>> GetTree(CancellationToken ct = default);
    Task<List<CategoryListItemResponse>> GetFlatList(CancellationToken ct = default);
    Task<CategoryNodeResponse> GetById(int categoryId, CancellationToken ct = default);
    Task<CategoryNodeResponse> Create(CreateCategoryRequest request, CancellationToken ct = default);
    Task<CategoryNodeResponse> Update(int categoryId, UpdateCategoryRequest request, CancellationToken ct = default);
    Task<GeneralResponse> Delete(int categoryId, CancellationToken ct = default);
    Task<StorageSyncReport> SyncStorage(CancellationToken ct = default);
}