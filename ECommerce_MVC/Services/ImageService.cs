namespace ECommerce_MVC.Services;

// Contrôle et enregistre les images envoyées depuis l'administration.
public class ImageService
{
    private const long MaxFileSize = 2 * 1024 * 1024;
    private const string UploadFolder = "uploads";

    private readonly IWebHostEnvironment _environment;

    public ImageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    // Retourne un message d'erreur, ou null si l'image est acceptée.
    public async Task<string?> ValidateAsync(IFormFile file)
    {
        if (file.Length == 0 || file.Length > MaxFileSize)
        {
            return "L'image doit peser moins de 2 Mo.";
        }

        return await DetectExtensionAsync(file) == null
            ? "Format non accepté : choisissez une image JPG, PNG ou WebP."
            : null;
    }

    // Le nom d'origine n'est jamais utilisé : un nouveau nom unique est généré.
    public async Task<string> SaveAsync(IFormFile file)
    {
        string extension = await DetectExtensionAsync(file)
            ?? throw new InvalidOperationException("L'image doit être validée avant d'être enregistrée.");
        string fileName = Guid.NewGuid().ToString("N") + extension;

        string folder = Path.Combine(_environment.WebRootPath, UploadFolder);
        Directory.CreateDirectory(folder);

        await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew);
        await file.CopyToAsync(stream);
        return $"/{UploadFolder}/{fileName}";
    }

    // Supprime une image envoyée ; les images de démonstration (/images) sont conservées.
    public void DeleteUploaded(string? imageUrl)
    {
        if (imageUrl == null || !imageUrl.StartsWith($"/{UploadFolder}/"))
        {
            return;
        }

        File.Delete(Path.Combine(_environment.WebRootPath, UploadFolder, Path.GetFileName(imageUrl)));
    }

    // Lit les premiers octets du fichier : un simple changement d'extension ne suffit pas à tromper le site.
    private static async Task<string?> DetectExtensionAsync(IFormFile file)
    {
        byte[] header = new byte[12];
        await using Stream stream = file.OpenReadStream();
        int bytesRead = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        if (bytesRead < header.Length)
        {
            return null;
        }

        if (header.AsSpan(0, 3).SequenceEqual(new byte[] { 0xFF, 0xD8, 0xFF }))
        {
            return ".jpg";
        }
        if (header.AsSpan(0, 4).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }))
        {
            return ".png";
        }
        if (header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }
        return null;
    }
}
