namespace NotesManager.Domain.Models
{
    public class ApiResponse<T> : ApiResponse
    {
        public ApiResponse(bool success, string message, T data) : base(success, message)
        {
            Data = data;
        }

        public T Data { get; set; }
    }

    public class ApiResponseError<T> : ApiResponse
    {
        public ApiResponseError(string message, T errors) : base(false, message)
        {
            Errors = errors;
        }

        public T Errors { get; set; }
    }

    public class ApiResponse
    {
        public ApiResponse(bool success, string message)
        {
            Success = success;
            Message = message;
        }

        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
