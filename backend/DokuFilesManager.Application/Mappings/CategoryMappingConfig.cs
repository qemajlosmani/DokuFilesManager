using DokuFilesManager.Contracts.Categories;
using DokuFilesManager.Domain.Entities.Storage;
using Mapster;

namespace DokuFilesManager.Application.Mappings;

public class CategoryMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Category, CategoryNodeResponse>()
            .Map(dest => dest.CategoryId, src => src.CategoryId)
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.FolderPath, src => src.FolderPath)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.ParentId, src => src.ParentId)
            .Map(dest => dest.IsActive, src => src.IsActive)
            .Map(dest => dest.SortOrder, src => src.SortOrder)
            .Map(dest => dest.CreatedAt, src => src.created_at)
            .Map(dest => dest.ModifiedAt, src => src.modified_at)
            .Ignore(dest => dest.Children);

        config.NewConfig<Category, CategoryListItemResponse>()
            .Map(dest => dest.CategoryId, src => src.CategoryId)
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.FolderPath, src => src.FolderPath)
            .Map(dest => dest.ParentId, src => src.ParentId)
            .Map(dest => dest.IsActive, src => src.IsActive)
            .Map(dest => dest.Depth, _ => 0)
            .Map(dest => dest.FullLabel, _ => string.Empty);
    }
}