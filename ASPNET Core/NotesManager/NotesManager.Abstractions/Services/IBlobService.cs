using Microsoft.AspNetCore.Http;

namespace NotesManager.Abstractions.Services
{
    public interface IBlobService
    {
        /// <summary>
        /// Uploads a form file.
        /// </summary>
        /// <param name="file">File to upload.</param>
        /// <param name="key">Path of the file in storage.</param>
        /// <param name="ContentType">MIME type, like image/png.</param>
        /// <returns>true if uploaded.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<bool> UploadAsync(IFormFile file, string key, string ContentType, CancellationToken cancellationToken = default);
        /// <summary>
        /// Uploads a stream.
        /// </summary>
        /// <param name="stream">Data to upload.</param>
        /// <param name="key">Path of the file in storage.</param>
        /// <param name="ContentType">MIME type, like image/png.</param>
        /// <returns>true if uploaded.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<bool> UploadAsync(Stream stream, string key, string ContentType, CancellationToken cancellationToken = default);
        /// <summary>
        /// Creates a temporary link to open the file.
        /// </summary>
        /// <param name="key">Path of the file in storage.</param>
        /// <returns>The link.</returns>
        public Task<string> GetFileUrlAsync(string key);
        /// <summary>
        /// Downloads a file.
        /// </summary>
        /// <param name="Key">Path of the file in storage.</param>
        /// <returns>The file stream, or null if it fails.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<Stream?> DownloadFileAsync(string Key, CancellationToken cancellationToken = default);
        /// <summary>
        /// Deletes a file.
        /// </summary>
        /// <param name="Key">Path of the file in storage.</param>
        /// <returns>true if deleted.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<bool> DeleteAsync(string Key, CancellationToken cancellationToken = default);
    }
}
