using DokuFilesManager.Contracts.File;
using DokuFilesManager.Domain.Entities.File;
using Mapster;

namespace DokuFilesManager.Application.Mappings;

public class FileMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Files, FileListItemResponse>()
            .Map(dest => dest.FileId, src => src.FileId)
            .Map(dest => dest.OriginalFileName, src => src.OriginalFileName)
            .Map(dest => dest.StoredFileName, src => src.StoredFileName)
            .Map(dest => dest.RelativePath, src => src.RelativePath)
            .Map(dest => dest.MimeType, src => src.MimeType)
            .Map(dest => dest.Extension, src => src.Extension)
            .Map(dest => dest.FileSizeBytes, src => src.FileSizeBytes)
            .Map(dest => dest.CategoryId, src => src.CategoryId)
            .Map(dest => dest.CategoryName, src => src.Category != null ? src.Category.Name : null)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.ExtractionStatus, src => src.ExtractionStatus.ToString())
            .Map(dest => dest.ExtractionErrorMessage, src => src.ExtractionErrorMessage)
            .Map(dest => dest.Starred, src => src.Starred)
            .Map(dest => dest.CreatedAt, src => src.created_at)
            .Map(dest => dest.ModifiedAt, src => src.modified_at);
    }
}