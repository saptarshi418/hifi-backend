namespace Core.Result
{
    public class ServiceResultData<T>
    {
        public bool Success { get; private set; }
        public string? Error { get; private set; }
        public T? Data { get; private set; }

        public static ServiceResultData<T> Ok(T data) => new() { Success = true, Data = data };

        public static ServiceResultData<T> Fail(string error) => new() { Success = false, Error = error };



    }
}
