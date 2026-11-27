using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;
using Udemy.PhotoStock.API.Options;

namespace Udemy.PhotoStock.API.Services
{
    public interface IMinioStorageService
    {
        Task EnsureBucketExistsAsync(CancellationToken cancellationToken = default);
        Task<string> UploadPhotoAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default);
        Task<(MemoryStream Stream, string ContentType)?> GetPhotoAsync(string fileName, CancellationToken cancellationToken = default);
        Task<bool> DeletePhotoAsync(string fileName, CancellationToken cancellationToken = default);
    }

    public class MinioStorageService : IMinioStorageService
    {
        private readonly IMinioClient _minioClient;
        private readonly MinioOptions _options;
        private readonly ILogger<MinioStorageService> _logger;

        public MinioStorageService(IMinioClient minioClient, IOptions<MinioOptions> options, ILogger<MinioStorageService> logger)
        {
            _minioClient = minioClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task EnsureBucketExistsAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var beArgs = new BucketExistsArgs().WithBucket(_options.BucketName);
                bool found = await _minioClient.BucketExistsAsync(beArgs, cancellationToken);
                if (!found)
                {
                    var mbArgs = new MakeBucketArgs().WithBucket(_options.BucketName);
                    await _minioClient.MakeBucketAsync(mbArgs, cancellationToken);
                    _logger.LogInformation("Bucket '{BucketName}' created successfully in MinIO.", _options.BucketName);

                    // Set read-only policy for public image retrieval
                    var policy = $@"{{
                        ""Version"": ""2012-10-17"",
                        ""Statement"": [
                            {{
                                ""Effect"": ""Allow"",
                                ""Principal"": {{""AWS"": [""*""]}},
                                ""Action"": [""s3:GetObject""],
                                ""Resource"": [""arn:aws:s3:::{_options.BucketName}/*""]
                            }}
                        ]
                    }}";

                    var spArgs = new SetPolicyArgs()
                        .WithBucket(_options.BucketName)
                        .WithPolicy(policy);
                    await _minioClient.SetPolicyAsync(spArgs, cancellationToken);
                    _logger.LogInformation("Public-read policy applied to bucket '{BucketName}'.", _options.BucketName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure bucket '{BucketName}' exists in MinIO.", _options.BucketName);
                throw;
            }
        }

        public async Task<string> UploadPhotoAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
        {
            if (stream.Position != 0 && stream.CanSeek)
            {
                stream.Position = 0;
            }

            var putObjectArgs = new PutObjectArgs()
                .WithBucket(_options.BucketName)
                .WithObject(fileName)
                .WithStreamData(stream)
                .WithObjectSize(stream.Length)
                .WithContentType(contentType);

            await _minioClient.PutObjectAsync(putObjectArgs, cancellationToken);
            _logger.LogInformation("Uploaded '{FileName}' ({Length} bytes, {ContentType}) to MinIO bucket '{BucketName}'.", fileName, stream.Length, contentType, _options.BucketName);

            return $"photos/{fileName}";
        }

        public async Task<(MemoryStream Stream, string ContentType)?> GetPhotoAsync(string fileName, CancellationToken cancellationToken = default)
        {
            try
            {
                var statArgs = new StatObjectArgs()
                    .WithBucket(_options.BucketName)
                    .WithObject(fileName);
                var stat = await _minioClient.StatObjectAsync(statArgs, cancellationToken);

                var memoryStream = new MemoryStream();
                var getArgs = new GetObjectArgs()
                    .WithBucket(_options.BucketName)
                    .WithObject(fileName)
                    .WithCallbackStream(async (stream, ct) =>
                    {
                        await stream.CopyToAsync(memoryStream, ct);
                    });

                await _minioClient.GetObjectAsync(getArgs, cancellationToken);
                memoryStream.Position = 0;

                var contentType = !string.IsNullOrEmpty(stat.ContentType) ? stat.ContentType : GetContentTypeFromExtension(fileName);
                return (memoryStream, contentType);
            }
            catch (ObjectNotFoundException)
            {
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to retrieve '{FileName}' from MinIO.", fileName);
                return null;
            }
        }

        public async Task<bool> DeletePhotoAsync(string fileName, CancellationToken cancellationToken = default)
        {
            try
            {
                var removeArgs = new RemoveObjectArgs()
                    .WithBucket(_options.BucketName)
                    .WithObject(fileName);
                await _minioClient.RemoveObjectAsync(removeArgs, cancellationToken);
                _logger.LogInformation("Deleted '{FileName}' from MinIO bucket '{BucketName}'.", fileName, _options.BucketName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete '{FileName}' from MinIO.", fileName);
                return false;
            }
        }

        private static string GetContentTypeFromExtension(string fileName)
        {
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                ".svg" => "image/svg+xml",
                _ => "application/octet-stream"
            };
        }
    }
}
