namespace NotesManager.Services
{
    /// <summary>
    /// Result of a service call: success flag, message and optional data.
    /// </summary>
    /// <typeparam name="T">Type of the returned data.</typeparam>
    public class ServiceResult<T>
    {
        /// <summary>true when the call worked.</summary>
        public bool Success { get; set; }
        /// <summary>true when something unexpected went wrong, not just a failed check.</summary>
        public bool ErrorOccured { get; set; }
        /// <summary>Message to show to the user.</summary>
        public string? Message { get; set; } = string.Empty;
        /// <summary>Returned data, if any.</summary>
        public T? Data { get; set; }

        /// <summary>
        /// Creates a success result.
        /// </summary>
        /// <param name="data">Data to return.</param>
        /// <param name="message">Success message.</param>
        public static ServiceResult<T> Ok(T data, string message)
        {
            return new ServiceResult<T>()
            {
                Data = data,
                Message = message,
                Success = true
            };
        }

        /// <summary>
        /// Creates a failed result, for example when a check does not pass.
        /// </summary>
        /// <param name="message">Reason it failed.</param>
        public static ServiceResult<T> Fail(string message)
        {
            return new ServiceResult<T>()
            {
                Message = message,
                Success = false
            };
        }

        /// <summary>
        /// Creates a result for an unexpected error.
        /// </summary>
        /// <param name="message">Error message.</param>
        public static ServiceResult<T> Error(string message)
        {
            return new ServiceResult<T>()
            {
                ErrorOccured = true,
                Message = message,
                Success = false
            };
        }
    }
}
