namespace EmlakOtomasyonu.Business
{
    /// <summary>
    /// İş katmanı işlemlerinin başarı durumunu ve kullanıcıya gösterilecek Türkçe mesajı taşıyan sonuç modeli.
    /// </summary>
    public class ServiceResult
    {
        public bool IsSuccess { get; protected set; }
        public string Message { get; protected set; } = string.Empty;

        public static ServiceResult Success(string message = "İşlem başarıyla tamamlandı.")
        {
            return new ServiceResult
            {
                IsSuccess = true,
                Message = message
            };
        }

        public static ServiceResult Failure(string message)
        {
            return new ServiceResult
            {
                IsSuccess = false,
                Message = message
            };
        }
    }

    /// <summary>
    /// Veri döndüren iş katmanı işlemleri için generic sonuç modeli.
    /// </summary>
    public class ServiceResult<T> : ServiceResult
    {
        public T? Data { get; private set; }

        public static ServiceResult<T> Success(T data, string message = "İşlem başarıyla tamamlandı.")
        {
            return new ServiceResult<T>
            {
                IsSuccess = true,
                Message = message,
                Data = data
            };
        }

        public new static ServiceResult<T> Failure(string message)
        {
            return new ServiceResult<T>
            {
                IsSuccess = false,
                Message = message,
                Data = default
            };
        }
    }
}
