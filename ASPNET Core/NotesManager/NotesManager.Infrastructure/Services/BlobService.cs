using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NotesManager.Abstractions.Services;

namespace NotesManager.Infrastructure.Services
{
    public class BlobService : IBlobService
    {
        private readonly ILogger<BlobService> logger;
        private readonly IAmazonS3 s3;

        private static string BucketName { get; set; } = string.Empty;

        public BlobService(
            ILogger<BlobService> logger,
            IAmazonS3 amazons3,
            IConfiguration configuration
        )
        {
            this.logger = logger;
            this.s3 = amazons3;

            // Get the Bucket Name from the configuration
            BucketName = configuration.GetValue<string>("AWS_BucketName") ?? string.Empty;
        }

        /// <inheritdoc/>
        public async Task<bool> UploadAsync(Stream stream, string key, string ContentType, CancellationToken cancellationToken = default)
        {
            PutObjectRequest putobjectRequest = new()
            {
                BucketName = BucketName,
                ContentType = ContentType,
                Key = key,
                InputStream = stream
            };

            logger.LogInformation("Uploading file Filepath={FilePath} to Amazon S3", key);

            try
            {
                var response = await s3.PutObjectAsync(putobjectRequest, cancellationToken);

                // Check the status 
                if (response.HttpStatusCode != System.Net.HttpStatusCode.OK)
                {
                    logger.LogInformation("Something happened when uploading the file for key={Key} which returned the Status Code={StatusCode}", key, response.HttpStatusCode.ToString());
                    return false;
                }
                return true;
            }
            catch (AmazonS3Exception s3ex)
            {
                logger.LogError(s3ex, "Error Occured when uploading the file in {key}", key);
                return false;
            }
            // A cancelled request is not a failed upload, so let the cancellation go up
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error ocurred");
                return false;
            }
        }

        /// <inheritdoc/>
        public async Task<bool> UploadAsync(IFormFile file, string key, string ContentType, CancellationToken cancellationToken = default)
        {
            using var stream = file.OpenReadStream();
            return await UploadAsync(stream, key, ContentType, cancellationToken);
        }

        /// <inheritdoc/>
        public Task<string> GetFileUrlAsync(string key)
        {
            GetPreSignedUrlRequest request = new()
            {
                BucketName = BucketName,
                Key = key,
                Expires = DateTime.UtcNow.AddMinutes(2)
            };

            return s3.GetPreSignedURLAsync(request);
        }

        /// <inheritdoc/>
        public async Task<Stream?> DownloadFileAsync(string Key, CancellationToken cancellationToken = default)
        {
            GetObjectRequest request = new()
            {
                BucketName = BucketName,
                Key = Key,
                ResponseExpires = DateTime.UtcNow.AddMinutes(10)
            };
            try
            {
                GetObjectResponse res = await s3.GetObjectAsync(request, cancellationToken);
                if (res == null)
                {
                    return null;
                }
                return res.ResponseStream;
            }
            catch (AmazonS3Exception s3ex)
            {
                logger.LogError(s3ex, s3ex.Message);
                return null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, ex.Message);
                return null;
            }
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAsync(string Key, CancellationToken cancellationToken = default)
        {
            DeleteObjectRequest request = new()
            {
                BucketName = BucketName,
                Key = Key
            };

            logger.LogInformation("Deleting the Attachment for Key={Key}", Key);
            try
            {
                var res = await s3.DeleteObjectAsync(request, cancellationToken);
                return true;
            }
            catch (AmazonS3Exception s3ex)
            {
                logger.LogError(s3ex, s3ex.Message);
                return false;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, ex.Message);
                return false;
            }

        }
    }
}
