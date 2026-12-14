using Business.Core.Entities;

namespace Business.Models.Exceptions;

public class InvalidCurrencyCodeException : BaseException
{
	public InvalidCurrencyCodeException(string message) : this(message, null)
	{
	}

	public InvalidCurrencyCodeException(string message, Exception? innerException) : base(message, innerException)
	{
	}
}
