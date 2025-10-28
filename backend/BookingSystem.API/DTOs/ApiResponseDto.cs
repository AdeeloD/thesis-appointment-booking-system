namespace BookingSystem.API.DTOs
{
    public class ApiResponseDto<T>
    {
        public T Data { get; set; } = default!;
        public bool Success { get; set; } = true;
        public string Message { get; set; } = string.Empty;
        public List<string> Errors { get; set; } = new List<string>();

        public static ApiResponseDto<T> SuccessResponse(T data, string message = "")
        {
            return new ApiResponseDto<T>
            {
                Data = data,
                Success = true,
                Message = message
            };
        }

        public static ApiResponseDto<T> ErrorResponse(List<string> errors, string message = "")
        {
            return new ApiResponseDto<T>
            {
                Success = false,
                Message = message,
                Errors = errors
            };
        }

        public static ApiResponseDto<T> ErrorResponse(string error, string message = "")
        {
            return new ApiResponseDto<T>
            {
                Success = false,
                Message = message,
                Errors = new List<string> { error }
            };
        }
    }

    public class PaginatedResponseDto<T>
    {
        public List<T> Data { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }

        public static PaginatedResponseDto<T> Create(List<T> data, int totalCount, int pageNumber, int pageSize)
        {
            return new PaginatedResponseDto<T>
            {
                Data = data,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };
        }
    }
}