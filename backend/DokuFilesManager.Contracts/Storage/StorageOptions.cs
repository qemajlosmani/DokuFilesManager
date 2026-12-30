namespace DokuFilesManager.Contracts.Storage;

public class StorageOptions
{
    public const string SectionName = "Storage";
    public string BasePath { get; set; } = string.Empty;
    public string TessDataPath { get; set; } = "./tessdata";
    public string TessLanguages { get; set; } = "eng+deu+sqi";

}
