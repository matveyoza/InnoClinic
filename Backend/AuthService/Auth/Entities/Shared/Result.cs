using Microsoft.AspNetCore.Http;

namespace Entities.Shared
{
    public class Result
    {
        public bool IsSuccess { get; }
        public int StatusCode { get; }

        protected Result(bool isSuccess, int? statusCode = null)
        {
            IsSuccess = isSuccess;
            StatusCode = statusCode ?? (isSuccess ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest);
        }

        public static Result Success(int statusCode = StatusCodes.Status200OK) =>
            new(true, statusCode);

        public static Result Failure(int statusCode = StatusCodes.Status400BadRequest) =>
            new(false, statusCode);

        public static Result<T> Success<T>(T value, int statusCode = StatusCodes.Status200OK) =>
            Result<T>.Success(value, statusCode);

        public static Result<T> Failure<T>(Error error, int statusCode = StatusCodes.Status400BadRequest) =>
            Result<T>.Failure(error, statusCode);
    }

    public class Result<T> : Result
    {
        private readonly T? _value;

        public T Value => IsSuccess
            ? _value!
            : throw new InvalidOperationException("Cannot access Value of a failed result.");

        private Result(bool isSuccess, T? value, Error error, int? statusCode = null)
            : base(isSuccess, error, statusCode)
        {
            _value = value;
        }

        public static Result<T> Success(T value, int statusCode = StatusCodes.Status200OK) =>
            new(true, value, Error.None, statusCode);

        public new static Result<T> Failure(Error error, int statusCode = StatusCodes.Status400BadRequest) =>
            new(false, default, error, statusCode);
    }
}
