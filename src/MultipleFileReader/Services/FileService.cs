using MultipleFileReader.Interface;
using System.Globalization;
using System.Security.Cryptography;

namespace MultipleFileReader.Services
{
    public class FileService : IFileServices
    {
        public IEnumerable<FileModel> ReadFilesAConcurrent(List<IFormFile> files)
        {
            var models = new FileModel[files.Count];

            Parallel.For(0, files.Count, index =>
            {
                models[index] = Process(files[index]);
            });

            return models;
        }

        public IEnumerable<FileModel> ReadFile(List<IFormFile> files)
        {
            var models = new List<FileModel>(files.Count);

            foreach (var file in files)
            {
                models.Add(Process(file));
            }

            return models;
        }

        private static FileModel Process(IFormFile file)
        {
            using var stream = file.OpenReadStream();
            using var sha256 = SHA256.Create();
            var hash = Convert.ToHexString(sha256.ComputeHash(stream));

            return new FileModel
            {
                Name = file.FileName,
                Size = string.Create(CultureInfo.InvariantCulture, $"{file.Length / 1024.0:F2} KB"),
                Type = file.ContentType,
                Hash = hash,
                Modified = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            };
        }
    }
}
