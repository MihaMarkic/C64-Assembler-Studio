using System.Runtime.Serialization;

namespace C64AssemblerStudio.Engine.Exceptions;

public class ProfilerException: Exception
{
	public  ProfilerException(string message) : base(message)
	{ }

	public ProfilerException()
	{
	}

	protected ProfilerException(SerializationInfo info, StreamingContext context) : base(info, context)
	{
	}

	public ProfilerException(string? message, Exception? innerException) : base(message, innerException)
	{
	}
}