using Microsoft.AspNetCore.Http;

namespace Entities.Shared
{
    namespace Entities.Shared
    {
        public class Result
        {
            public bool IsSuccess { get; }
            public int StatusCode { get; }
            public string? ErrorMessage { get; }

            protected Result(bool isSuccess, int? statusCode = null, string? errorMessage = null)
            {
                IsSuccess = isSuccess;
                StatusCode = statusCode ?? (isSuccess ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest);
                ErrorMessage = isSuccess ? null : errorMessage;
            }

            public static Result Success(int statusCode = StatusCodes.Status200OK) =>
                new(true, statusCode);

            public static Result Failure(string? errorMessage = null, int statusCode = StatusCodes.Status400BadRequest) =>
                new(false, statusCode, errorMessage);
        }

        public class Result<T> : Result
        {
            private readonly T? _value;

            public T Value => _value!;

            private Result(bool isSuccess, T? value, int? statusCode = null, string? errorMessage = null)
                : base(isSuccess, statusCode, errorMessage)
            {
                _value = value;
            }

            public static Result<T> Success(T value, int statusCode = StatusCodes.Status200OK) =>
                new(true, value, statusCode);

            public new static Result<T> Failure(string? errorMessage = null, int statusCode = StatusCodes.Status400BadRequest) =>
                new(false, default, statusCode, errorMessage);
        }
    }
}